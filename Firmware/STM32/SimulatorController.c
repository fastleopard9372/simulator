// Handheld controller for the civilian UAV simulator, for the STM32F103C8T6 ("Blue Pill" board).
// It only tells the simulator over Bluetooth where the sticks and switches are. It cannot control a real aircraft.
//
//   Pin A0        roll stick        middle contact of the potentiometer, outer contacts to 3.3V and GND, never to 5V
//   Pin A1        pitch stick       more voltage = stick pushed forward
//   Pin A2        throttle stick    more voltage = up
//   Pin A3        yaw stick         more voltage = right
//   Pin B12       ARM switch        switches and buttons connect the pin to GND, no resistor needed
//   Pin B13       MODE switch, side 2      A three-position switch (ON-OFF-ON): its middle is mode 1.
//   Pin B14       MODE switch, side 3
//   Pin B15       CAMERA button
//   Pin A8        RESTART button
//   Pin A9        RX of the HC-05 or HC-06 Bluetooth module, directly (both use 3.3 V)
//   Pin C13       light on the board, flashes once a second while the controller runs
//
// This file needs no other library. It works in STM32CubeIDE, Keil and with build.bat; see Documentation/HARDWARE_SETUP.md.

#include <stdint.h>

// ---- settings ----
#define CRYSTAL_MHZ 8           // crystal on the board, 4 to 16. Without a crystal the 8 MHz oscillator inside the chip is used
#define BAUD_RATE   9600        // must be the same as in the Bluetooth module; faster means less delay (up to 115200)

// Milliseconds between two packets. A packet has up to 54 characters, so slow lines need more time.
#define PACKET_MS (BAUD_RATE >= 38400 ? 20 : BAUD_RATE >= 19200 ? 30 : 60)

// ---- addresses from the reference manual RM0008 ----
#define REGISTER(address) (*(volatile uint32_t *)(address))
#define RCC_CR       REGISTER(0x40021000)
#define RCC_CFGR     REGISTER(0x40021004)
#define RCC_APB2ENR  REGISTER(0x40021018)
#define GPIOA_CRL    REGISTER(0x40010800)
#define GPIOA_CRH    REGISTER(0x40010804)
#define GPIOA_IDR    REGISTER(0x40010808)
#define GPIOA_BSRR   REGISTER(0x40010810)
#define GPIOB_CRH    REGISTER(0x40010C04)
#define GPIOB_IDR    REGISTER(0x40010C08)
#define GPIOB_BSRR   REGISTER(0x40010C10)
#define GPIOC_CRH    REGISTER(0x40011004)
#define GPIOC_BSRR   REGISTER(0x40011010)
#define ADC1_SR      REGISTER(0x40012400)
#define ADC1_CR2     REGISTER(0x40012408)
#define ADC1_SMPR2   REGISTER(0x40012410)
#define ADC1_SQR3    REGISTER(0x40012434)
#define ADC1_DR      REGISTER(0x4001244C)
#define USART1_SR    REGISTER(0x40013800)
#define USART1_DR    REGISTER(0x40013804)
#define USART1_BRR   REGISTER(0x40013808)
#define USART1_CR1   REGISTER(0x4001380C)
#define IWDG_KR      REGISTER(0x40003000)
#define IWDG_PR      REGISTER(0x40003004)
#define IWDG_RLR     REGISTER(0x40003008)
#define SYSTICK_CTRL REGISTER(0xE000E010)
#define SYSTICK_LOAD REGISTER(0xE000E014)
#define SYSTICK_VAL  REGISTER(0xE000E018)
#define DBGMCU_CR    REGISTER(0xE0042004)

static uint32_t channel[8];             // 0 to 1000: roll, pitch, throttle, yaw, arm, mode, camera, restart
static uint16_t sequence;
static uint8_t checksum;

// ---- hardware ----

// Runs the chip directly from the crystal, or from the oscillator inside the chip if the crystal does not start.
static uint32_t StartClock(void)
{
    uint32_t wait;
    RCC_CR |= 1u << 0;                          // oscillator inside the chip on
    while (!(RCC_CR & (1u << 1))) { }
    RCC_CFGR = 0;                               // use it, with no dividers
    while (RCC_CFGR & 0xCu) { }
    RCC_CR |= 1u << 16;                         // crystal on
    for (wait = 0; wait < 100000u; wait++)
        if (RCC_CR & (1u << 17)) {              // it runs
            RCC_CFGR = 1;
            while ((RCC_CFGR & 0xCu) != 0x4u) { }
            return CRYSTAL_MHZ * 1000000u;
        }
    return 8000000u;
}

static void Start(void)
{
    uint32_t clock = StartClock();
    volatile uint32_t wait;
    RCC_APB2ENR |= 1u << 2 | 1u << 3 | 1u << 4 | 1u << 9 | 1u << 14;        // ports A, B and C, converter, serial port
    GPIOA_CRL = 0x44440000u;                                                // A0 to A3 measure voltages
    GPIOA_CRH = (GPIOA_CRH & 0xFFFFF000u) | 0x4A8u;                         // A8 with pull-up, A9 serial output
    GPIOA_BSRR = 1u << 8;
    GPIOB_CRH = (GPIOB_CRH & 0x0000FFFFu) | 0x88880000u;                    // B12 to B15 with pull-up
    GPIOB_BSRR = 0xF000u;
    GPIOC_CRH = (GPIOC_CRH & 0xFF0FFFFFu) | 0x00200000u;                    // C13 is an output

    ADC1_SMPR2 = 0xFFFu;                        // longest measuring time for A0 to A3
    ADC1_CR2 = 1u;                              // converter on
    for (wait = 0; wait < 100; wait++) { }
    ADC1_CR2 |= 1u << 3;                        // calibrate it
    while (ADC1_CR2 & (1u << 3)) { }
    ADC1_CR2 |= 1u << 2;
    while (ADC1_CR2 & (1u << 2)) { }
    ADC1_CR2 |= 7u << 17 | 1u << 20;            // measurements are started by the program

    USART1_BRR = (clock + BAUD_RATE / 2) / BAUD_RATE;
    USART1_CR1 = 1u << 13 | 1u << 3;            // serial port and transmitter on

    SYSTICK_LOAD = clock / 1000 * PACKET_MS - 1;
    SYSTICK_VAL = 0;
    SYSTICK_CTRL = 5;                           // timer on, no interrupt

    DBGMCU_CR |= 1u << 8;                       // the watchdog stops while a debugger holds the program
    IWDG_KR = 0xCCCCu;                          // watchdog: starts the chip again if the program hangs for 2 seconds
    IWDG_KR = 0x5555u;
    IWDG_PR = 4;
    IWDG_RLR = 1250;
}

static void WaitForNextPacket(void)
{
    while (!(SYSTICK_CTRL & (1u << 16))) { }
    IWDG_KR = 0xAAAAu;
}

static void Send(char letter)
{
    while (!(USART1_SR & (1u << 7))) { }        // the transmitter takes the next character
    USART1_DR = (uint8_t)letter;
    checksum ^= (uint8_t)letter;
}

// ---- sticks and switches ----

// The average of 16 measurements keeps the stick steady.
static uint32_t ReadStick(uint32_t input)
{
    uint32_t sum = 0, i;
    ADC1_SQR3 = input;
    for (i = 0; i < 16; i++) {
        ADC1_CR2 |= 1u << 22;                   // start
        while (!(ADC1_SR & (1u << 1))) { }
        sum += ADC1_DR & 0xFFFu;
    }
    return (sum * 1000 + 32760) / 65520;        // 16 x 4095 = 65520
}

static void ReadControls(void)
{
    uint32_t i, open = GPIOB_IDR;               // a pressed button reads 0
    for (i = 0; i < 4; i++) channel[i] = ReadStick(i);
    channel[4] = open & (1u << 12) ? 0 : 1000;
    channel[5] = !(open & (1u << 14)) ? 1000 : !(open & (1u << 13)) ? 500 : 0;
    channel[6] = open & (1u << 15) ? 0 : 1000;
    channel[7] = GPIOA_IDR & (1u << 8) ? 0 : 1000;
}

// ---- packet: UAV1,sequence,ch1,...,ch8*checksum and a line feed, see Documentation/BLUETOOTH_PROTOCOL.md ----

static void SendNumber(uint32_t value)
{
    static const uint16_t places[4] = { 10000, 1000, 100, 10 };
    uint32_t i, digit, started = 0;
    for (i = 0; i < 4; i++) {
        for (digit = '0'; value >= places[i]; digit++) value -= places[i];
        if (digit != '0') started = 1;
        if (started) Send((char)digit);
    }
    Send((char)('0' + value));
}

static void SendHex(uint32_t value) { Send((char)(value < 10 ? '0' + value : 'A' + value - 10)); }

static void SendPacket(void)
{
    uint32_t i, sum;
    checksum = 0;
    Send('U'); Send('A'); Send('V'); Send('1');
    Send(','); SendNumber(sequence++);
    for (i = 0; i < 8; i++) { Send(','); SendNumber(channel[i]); }
    sum = checksum;
    Send('*'); SendHex(sum >> 4); SendHex(sum & 15);
    Send('\n');                                 // no carriage return: the simulator would refuse the packet
}

// The start files of STM32CubeIDE and Keil call this function first. There is nothing to do in it.
__attribute__((weak)) void SystemInit(void) { }

int main(void)
{
    uint32_t lightTime = 0;
    Start();
    for (;;) {
        WaitForNextPacket();
        lightTime = (lightTime + PACKET_MS) % 1000;
        GPIOC_BSRR = lightTime < 100 ? 1u << 29 : 1u << 13;     // the light is on while C13 is low
        ReadControls();
        SendPacket();
    }
}
