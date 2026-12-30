// Starts the program when it is built with build.bat. STM32CubeIDE and Keil have their own start file: leave this one out there.
#include <stdint.h>

extern uint32_t _data_source, _data_start, _data_end, _bss_start, _bss_end, _stack_top;      // from stm32f103c8.ld
extern int main(void);

void Reset_Handler(void)
{
    uint32_t *from = &_data_source, *to;
    for (to = &_data_start; to < &_data_end; ) *to++ = *from++;
    for (to = &_bss_start; to < &_bss_end; ) *to++ = 0;
    main();
    for (;;) { }
}

static void Stop(void) { for (;;) { } }         // the watchdog then starts the chip again

// The program uses no interrupts, so only the 16 entries of the processor itself are needed.
__attribute__((section(".vectors"), used))
void (* const vectors[16])(void) = {
    (void (*)(void))&_stack_top, Reset_Handler, Stop, Stop, Stop, Stop, Stop, 0, 0, 0, 0, Stop, Stop, 0, Stop, Stop
};
