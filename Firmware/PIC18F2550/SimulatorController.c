// Handheld controller for the civilian UAV simulator, for the PIC18F2550 (also PIC18F2455, 4455 and 4550).
// It only tells the simulator over Bluetooth where the sticks and switches are. It cannot control a real aircraft.
//
//   Pin 2   RA0   roll stick        middle contact of the potentiometer, outer contacts to +5V and GND
//   Pin 3   RA1   pitch stick       more voltage = stick pushed forward
//   Pin 4   RA2   throttle stick    more voltage = up
//   Pin 5   RA3   yaw stick         more voltage = right
//   Pin 21  RB0   ARM switch        switches and buttons connect the pin to GND, no resistor needed
//   Pin 22  RB1   MODE switch, side 2      A three-position switch (ON-OFF-ON): its middle is mode 1.
//   Pin 23  RB2   MODE switch, side 3
//   Pin 24  RB3   CAMERA button
//   Pin 25  RB4   RESTART button
//   Pin 17  RC6   RX of the HC-05 or HC-06 Bluetooth module through 1k, and 2k from RX to GND (RX allows only 3.3 V)
//   Pin 11  RC0   light: LED with 470 ohms to GND, flashes once a second while the controller runs
//   Pin 1   MCLR  10k to +5V
//   Pin 20 to +5V, pins 8 and 19 to GND, with 100 nF between them close to the chip. Pin 14 stays open.
//   (pin numbers of the 28-pin PIC18F2550)
//
// Compiler: Microchip XC8 or SDCC. The settings are below; nothing else has to be changed for another board.

// ---- settings ----
#define CRYSTAL_MHZ 0           // 0 = the oscillator inside the chip, no crystal needed. Or the crystal on the board: 4 to 20
#define BAUD_RATE   9600        // must be the same as in the Bluetooth module; faster means less delay (up to 57600)

// ---- compiler and chip configuration ----
#if defined(__SDCC)
  #include <pic18f2550.h>
  #define RESTART_WATCHDOG() __asm__("clrwdt")
#else
  #include <xc.h>
  #define RESTART_WATCHDOG() CLRWDT()
#endif

#if CRYSTAL_MHZ == 0
  #define CLOCK_HZ 8000000UL
  #pragma config FOSC = INTOSCIO_EC
#elif CRYSTAL_MHZ <= 4
  #define CLOCK_HZ (CRYSTAL_MHZ * 1000000UL)
  #pragma config FOSC = XT_XT
#else
  #define CLOCK_HZ (CRYSTAL_MHZ * 1000000UL)
  #pragma config FOSC = HS
#endif
#pragma config CPUDIV = OSC1_PLL2       // the processor runs at the full speed of the oscillator
#pragma config FCMEN = OFF, IESO = OFF, VREGEN = OFF, LVP = OFF, XINST = OFF, STVREN = ON
#pragma config PWRT = ON, BOR = ON, BORV = 2, MCLRE = ON, PBADEN = OFF, LPT1OSC = OFF
#pragma config WDT = ON, WDTPS = 512    // starts the chip again if the program ever hangs for 2 seconds

// Time for one bit of a measurement, chosen by clock speed as in the data sheet (table 21-1).
#if CLOCK_HZ <= 11430000UL
  #define ADC_CLOCK 1                   // clock / 8
#else
  #define ADC_CLOCK 5                   // clock / 16
#endif

// Milliseconds between two packets. A packet has up to 54 characters, so slow lines need more time.
#if BAUD_RATE >= 38400
  #define PACKET_MS 20
#elif BAUD_RATE >= 19200
  #define PACKET_MS 30
#else
  #define PACKET_MS 60
#endif
#define BAUD_DIVIDER ((CLOCK_HZ + 2UL * BAUD_RATE) / (4UL * BAUD_RATE) - 1)
#define TIMER_START  (65536UL - CLOCK_HZ / 1024 * PACKET_MS / 1000)     // the timer counts clock / 4 / 256

static unsigned int channel[8];         // 0 to 1000: roll, pitch, throttle, yaw, arm, mode, camera, restart
static unsigned int sequence;
static unsigned char checksum;

// ---- hardware ----

static void Start(void)
{
#if CRYSTAL_MHZ == 0
    OSCCON = 0x70;                      // 8 MHz
#endif
    ADCON1 = 0x0B;                      // RA0 to RA3 measure voltages, all other pins are digital
    ADCON2 = 0xA0 | ADC_CLOCK;          // result in the lower 10 bits, 8 bit times to settle
    ADCON0 = 0x01;                      // converter on
    TRISA |= 0x0F;
    TRISB |= 0x1F;
    INTCON2 &= 0x7F;                    // pull-up resistors for port B
    LATC &= 0xFE;
    TRISC = (TRISC & 0xFE) | 0xC0;      // RC0 is an output; the serial port takes over RC6 and RC7

    SPBRGH = (unsigned char)(BAUD_DIVIDER >> 8);
    SPBRG = (unsigned char)(BAUD_DIVIDER & 0xFF);
    BAUDCON = 0x08;                     // 16-bit baud rate divider
    TXSTA = 0x24;                       // transmitter on, fast divider
    RCSTA = 0x80;                       // serial port on

    T0CON = 0x87;                       // 16-bit timer, clock / 4 / 256
    INTCON |= 0x04;                     // the first packet is sent at once
}

static void WaitForNextPacket(void)
{
    while (!(INTCON & 0x04)) ;          // timer has reached the end
    TMR0H = (unsigned char)(TIMER_START >> 8);
    TMR0L = (unsigned char)(TIMER_START & 0xFF);
    INTCON &= 0xFB;
    RESTART_WATCHDOG();
}

static void Send(unsigned char letter)
{
    while (!(PIR1 & 0x10)) ;            // the transmitter takes the next character
    TXREG = letter;
    checksum ^= letter;
}

// ---- sticks and switches ----

// The average of 16 measurements keeps the stick steady.
static unsigned int ReadStick(unsigned char input)
{
    unsigned int sum = 0;
    unsigned char i;
    ADCON0 = (unsigned char)(input << 2) | 0x01;
    for (i = 0; i < 16; i++) {
        ADCON0 |= 0x02;                 // start
        while (ADCON0 & 0x02) ;
        sum += ((unsigned int)ADRESH << 8) | ADRESL;
    }
    return (unsigned int)(((unsigned long)sum * 1000 + 8184) / 16368);      // 16 x 1023 = 16368
}

static void ReadControls(void)
{
    unsigned char i, open = PORTB;      // a pressed button reads 0
    for (i = 0; i < 4; i++) channel[i] = ReadStick(i);
    channel[4] = open & 0x01 ? 0 : 1000;
    channel[5] = !(open & 0x04) ? 1000 : !(open & 0x02) ? 500 : 0;
    channel[6] = open & 0x08 ? 0 : 1000;
    channel[7] = open & 0x10 ? 0 : 1000;
}

// ---- packet: UAV1,sequence,ch1,...,ch8*checksum and a line feed, see Documentation/BLUETOOTH_PROTOCOL.md ----

// Subtracts instead of dividing, because dividing is slow on this chip.
static void SendNumber(unsigned int value)
{
    static const unsigned int places[4] = { 10000, 1000, 100, 10 };
    unsigned char i, digit, started = 0;
    for (i = 0; i < 4; i++) {
        for (digit = '0'; value >= places[i]; digit++) value -= places[i];
        if (digit != '0') started = 1;
        if (started) Send(digit);
    }
    Send((unsigned char)('0' + value));
}

static void SendHex(unsigned char value) { Send((unsigned char)(value < 10 ? '0' + value : 'A' + value - 10)); }

static void SendPacket(void)
{
    unsigned char i, sum;
    checksum = 0;
    Send('U'); Send('A'); Send('V'); Send('1');
    Send(','); SendNumber(sequence++);
    for (i = 0; i < 8; i++) { Send(','); SendNumber(channel[i]); }
    sum = checksum;
    Send('*'); SendHex(sum >> 4); SendHex(sum & 15);
    Send('\n');                         // no carriage return: the simulator would refuse the packet
}

void main(void)
{
    unsigned int lightTime = 0;
    Start();
    for (;;) {
        WaitForNextPacket();
        lightTime += PACKET_MS;
        if (lightTime >= 1000) lightTime = 0;
        if (lightTime < 100) LATC |= 0x01; else LATC &= 0xFE;
        ReadControls();
        SendPacket();
    }
}
