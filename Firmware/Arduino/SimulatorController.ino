// Handheld controller for the civilian UAV simulator, for Arduino Uno and Nano.
// It only tells the simulator over Bluetooth where the sticks and switches are. It cannot control a real aircraft.
//
//   Pin A0        roll stick        middle contact of the potentiometer, outer contacts to 5V and GND
//   Pin A1        pitch stick       more voltage = stick pushed forward
//   Pin A2        throttle stick    more voltage = up
//   Pin A3        yaw stick         more voltage = right
//   Pin 2         ARM switch        switches and buttons connect the pin to GND, no resistor needed
//   Pin 3         MODE switch, side 2      A three-position switch (ON-OFF-ON): its middle is mode 1.
//   Pin 6         MODE switch, side 3
//   Pin 4         CAMERA button
//   Pin 5         RESTART button
//   Pin 10        TX of the HC-05 or HC-06 Bluetooth module
//   Pin 11        RX of the module through 1k, and 2k from RX to GND, because RX allows only 3.3 V
//   Pin 13        light on the board, flashes once a second while the controller runs

#include <SoftwareSerial.h>

// ---- settings ----
const long BAUD_RATE = 9600;            // must be the same as in the Bluetooth module; faster means less delay
SoftwareSerial bluetooth(10, 11);       // RX, TX
const byte stickPins[4] = { A0, A1, A2, A3 };           // roll, pitch, throttle, yaw
const byte ARM_PIN = 2, MODE2_PIN = 3, MODE3_PIN = 6, CAMERA_PIN = 4, RESTART_PIN = 5, LIGHT_PIN = 13;

// Milliseconds between two packets. A packet has up to 54 characters, so slow lines need more time.
const unsigned int PACKET_MS = BAUD_RATE >= 38400 ? 20 : BAUD_RATE >= 19200 ? 30 : 60;

unsigned int channel[8];                // 0 to 1000: roll, pitch, throttle, yaw, arm, mode, camera, restart
unsigned int sequence = 0;
byte checksum;

void setup() {
  bluetooth.begin(BAUD_RATE);
  pinMode(ARM_PIN, INPUT_PULLUP);
  pinMode(MODE2_PIN, INPUT_PULLUP);
  pinMode(MODE3_PIN, INPUT_PULLUP);
  pinMode(CAMERA_PIN, INPUT_PULLUP);
  pinMode(RESTART_PIN, INPUT_PULLUP);
  pinMode(LIGHT_PIN, OUTPUT);
}

void loop() {
  static unsigned long lastPacket = 0;
  if (millis() - lastPacket < PACKET_MS) return;
  lastPacket = millis();
  digitalWrite(LIGHT_PIN, lastPacket % 1000 < 100);
  readControls();
  sendPacket();
}

// ---- sticks and switches ----

void readControls() {
  for (byte i = 0; i < 4; i++) channel[i] = readStick(stickPins[i]);
  channel[4] = pressed(ARM_PIN) ? 1000 : 0;
  channel[5] = pressed(MODE3_PIN) ? 1000 : pressed(MODE2_PIN) ? 500 : 0;
  channel[6] = pressed(CAMERA_PIN) ? 1000 : 0;
  channel[7] = pressed(RESTART_PIN) ? 1000 : 0;
}

// The average of 16 measurements keeps the stick steady.
unsigned int readStick(byte pin) {
  unsigned long sum = 0;
  for (byte i = 0; i < 16; i++) sum += analogRead(pin);
  return (sum * 1000 + 8184) / 16368;   // 16 x 1023 = 16368
}

bool pressed(byte pin) { return digitalRead(pin) == LOW; }

// ---- packet: UAV1,sequence,ch1,...,ch8*checksum and a line feed, see Documentation/BLUETOOTH_PROTOCOL.md ----

void sendPacket() {
  checksum = 0;
  send('U'); send('A'); send('V'); send('1');
  send(','); sendNumber(sequence++);
  for (byte i = 0; i < 8; i++) { send(','); sendNumber(channel[i]); }
  byte sum = checksum;
  send('*'); sendHex(sum >> 4); sendHex(sum & 15);
  send('\n');                           // no carriage return: the simulator would refuse the packet
}

void sendNumber(unsigned int value) {
  static const unsigned int places[4] = { 10000, 1000, 100, 10 };
  bool started = false;
  for (byte i = 0; i < 4; i++) {
    char digit = '0';
    for (; value >= places[i]; digit++) value -= places[i];
    if (digit != '0') started = true;
    if (started) send(digit);
  }
  send('0' + value);
}

void sendHex(byte value) { send(value < 10 ? '0' + value : 'A' + value - 10); }

void send(char letter) {
  bluetooth.write(letter);
  checksum ^= letter;
}
