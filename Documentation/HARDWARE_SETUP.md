# Hardware setup

1. Pair an HC-05, HC-06 or compatible SPP module in Android system Bluetooth settings. Pairing is outside the app.
2. Set its UART to 9600 baud for `Firmware/Arduino/SimulatorController.ino`. Connect module TX to Arduino software RX pin 10. Level-shift Arduino TX pin 11 to the module RX voltage as required.
3. Use analog inputs A0..A3 for CH1..CH4 and active-low switches on pins 2..5 for CH5..CH8. The firmware transmits simulator packets only.
4. In the app on Android, open **Settings > Controller Setup** in the main menu. Press **Refresh list**, select the paired device and watch the eight channels.
5. Capture minimum, center and maximum for each channel, adjust source mapping and reversal, then press **Save**. In the flight pause menu choose **RC controller**, select the device and press **Connect**. Keep throttle low and arm off before pressing Resume after signal loss.

The firmware example targets Arduino Uno pin assignments. PIC18F2550 and STM32 can use the documented packet format with their own ADC, GPIO and UART drivers; board-specific pin assignments are not specified yet. No firmware communicates with a real flight controller.
