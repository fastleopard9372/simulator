// Simulator-only example. HC-05/HC-06 TX connects to Arduino pin 10 (RX).
// Arduino pin 11 (TX) must be level-shifted to the Bluetooth module RX.
#include <SoftwareSerial.h>
SoftwareSerial simulatorSerial(10, 11);
const byte axisPins[4] = {A0, A1, A2, A3};
const byte switchPins[4] = {2, 3, 4, 5};
unsigned int sequenceNumber = 0;
unsigned long nextPacket = 0;

void setup() {
  simulatorSerial.begin(9600);
  for (byte i = 0; i < 4; i++) pinMode(switchPins[i], INPUT_PULLUP);
}

void loop() {
  if ((long)(millis() - nextPacket) < 0) return;
  nextPacket = millis() + 20;
  int ch[8];
  for (byte i = 0; i < 4; i++) ch[i] = (int)((long)analogRead(axisPins[i]) * 1000L / 1023L);
  for (byte i = 0; i < 4; i++) ch[i + 4] = digitalRead(switchPins[i]) == LOW ? 1000 : 0;
  char payload[80];
  snprintf(payload, sizeof(payload), "UAV1,%u,%d,%d,%d,%d,%d,%d,%d,%d",
    sequenceNumber++, ch[0], ch[1], ch[2], ch[3], ch[4], ch[5], ch[6], ch[7]);
  byte crc = 0;
  for (char* p = payload; *p; p++) crc ^= (byte)*p;
  simulatorSerial.print(payload);
  simulatorSerial.print('*');
  if (crc < 16) simulatorSerial.print('0');
  simulatorSerial.println(crc, HEX);
}
