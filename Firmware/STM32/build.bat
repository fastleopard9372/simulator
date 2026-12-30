@echo off
rem Makes SimulatorController.hex. Needs the free "Arm GNU Toolchain" (arm-none-eabi-gcc) in the PATH.
cd /d "%~dp0"
arm-none-eabi-gcc -mcpu=cortex-m3 -mthumb -Os -Wall -Wextra -ffreestanding -nostdlib -T stm32f103c8.ld -o SimulatorController.elf SimulatorController.c startup.c -lgcc
if errorlevel 1 (echo. & echo Build failed. & pause & exit /b 1)
arm-none-eabi-objcopy -O ihex SimulatorController.elf SimulatorController.hex
del SimulatorController.elf
echo Created SimulatorController.hex
pause
