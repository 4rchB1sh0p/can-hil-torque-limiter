/*
 * Simulation-only ESP32 -> MCP2515 UDP/CAN gateway.
 * Requires an MCP2515 library exposing MCP_CAN (for example MCP_CAN_lib),
 * a correctly voltage-matched transceiver, and an isolated terminated bench.
 */

#include <SPI.h>
#include <WiFi.h>
#include <WiFiUdp.h>
#include <mcp_can.h>
#include "secrets.h"

namespace
{
constexpr uint16_t UdpPort = 15000;
constexpr size_t EnvelopeLength = 20;
constexpr uint8_t CanChipSelectPin = 5;
constexpr uint8_t CanInterruptPin = 4;
constexpr uint32_t MaximumStandardCanId = 0x7FF;

WiFiUDP udp;
MCP_CAN canController(CanChipSelectPin);
uint32_t acceptedPackets = 0;
uint32_t rejectedPackets = 0;
uint32_t canSendFailures = 0;

uint8_t crc8J1850(const uint8_t* data, size_t length)
{
    uint8_t crc = 0xFF;
    for (size_t index = 0; index < length; ++index)
    {
        crc ^= data[index];
        for (uint8_t bit = 0; bit < 8; ++bit)
        {
            crc = (crc & 0x80U) != 0U
                ? static_cast<uint8_t>((crc << 1U) ^ 0x1DU)
                : static_cast<uint8_t>(crc << 1U);
        }
    }

    return static_cast<uint8_t>(crc ^ 0xFFU);
}

bool decodeAndSend(const uint8_t* packet, size_t length)
{
    if (length != EnvelopeLength ||
        packet[0] != 'H' || packet[1] != 'I' || packet[2] != 'L' || packet[3] != '1' ||
        packet[4] != 1U || packet[5] != 0U || packet[10] > 8U ||
        crc8J1850(packet, EnvelopeLength - 1U) != packet[EnvelopeLength - 1U])
    {
        return false;
    }

    const uint32_t identifier =
        (static_cast<uint32_t>(packet[6]) << 24U) |
        (static_cast<uint32_t>(packet[7]) << 16U) |
        (static_cast<uint32_t>(packet[8]) << 8U) |
        static_cast<uint32_t>(packet[9]);
    if (identifier > MaximumStandardCanId)
    {
        return false;
    }

    const uint8_t dataLength = packet[10];
    const byte result = canController.sendMsgBuf(identifier, 0, dataLength, &packet[11]);
    if (result != CAN_OK)
    {
        ++canSendFailures;
        return false;
    }

    return true;
}
} // namespace

void setup()
{
    Serial.begin(115200);
    pinMode(CanInterruptPin, INPUT_PULLUP);

    WiFi.mode(WIFI_STA);
    WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
    while (WiFi.status() != WL_CONNECTED)
    {
        delay(250);
        Serial.print('.');
    }

    // IMPORTANT: MCP_8MHZ must match the actual module crystal.
    // Change bitrate only as part of a controlled network configuration.
    while (canController.begin(MCP_ANY, CAN_500KBPS, MCP_8MHZ) != CAN_OK)
    {
        Serial.println("MCP2515 initialization failed; retrying");
        delay(1000);
    }

    canController.setMode(MCP_NORMAL);
    udp.begin(UdpPort);
    Serial.printf("Gateway ready: %s:%u\n", WiFi.localIP().toString().c_str(), UdpPort);
}

void loop()
{
    const int packetSize = udp.parsePacket();
    if (packetSize <= 0)
    {
        delay(1);
        return;
    }

    uint8_t packet[EnvelopeLength] = {0};
    const int bytesRead = udp.read(packet, sizeof(packet));
    const bool accepted = bytesRead == static_cast<int>(EnvelopeLength) &&
        decodeAndSend(packet, static_cast<size_t>(bytesRead));
    if (accepted)
    {
        ++acceptedPackets;
    }
    else
    {
        ++rejectedPackets;
    }

    if (((acceptedPackets + rejectedPackets) % 100U) == 0U)
    {
        Serial.printf(
            "accepted=%lu rejected=%lu canFailures=%lu\n",
            static_cast<unsigned long>(acceptedPackets),
            static_cast<unsigned long>(rejectedPackets),
            static_cast<unsigned long>(canSendFailures));
    }
}
