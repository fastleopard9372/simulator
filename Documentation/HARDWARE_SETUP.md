# Hardware setup

How to build the remote control (RC) for the simulator and how to connect it. It only tells the simulator where the sticks and switches are. It cannot control a real aircraft.

There are three boards to choose from. Their programs do exactly the same.

| Board | Program | Supply |
| --- | --- | --- |
| Arduino Uno or Nano | `Firmware/Arduino/SimulatorController.ino` | 5 V |
| PIC18F2550 (also 2455, 4455, 4550) | `Firmware/PIC18F2550/SimulatorController.c` and `.hex` | 5 V |
| STM32F103C8T6 "Blue Pill" | `Firmware/STM32/SimulatorController.c` and `.hex` | 5 V at the board, 3.3 V at the sticks |

## Parts

- One of the boards above.
- Two joysticks with two axes each (for example KY-023), or four potentiometers of 10 kΩ.
- ARM: an on-off switch. MODE: a three-position switch (ON-OFF-ON). CAMERA and RESTART: two push buttons.
- Bluetooth module **HC-05 or HC-06**. Modules with Bluetooth LE only, such as HM-10, do not work.
- For Arduino and PIC: one resistor of 1 kΩ and one of 2 kΩ.
- For the PIC also: 10 kΩ, 470 Ω, an LED and a 100 nF capacitor.

## Wiring

| Part | Arduino | PIC18F2550, 28 pins | STM32 Blue Pill |
| --- | --- | --- | --- |
| Roll stick (left, right) | A0 | 2 (RA0) | A0 |
| Pitch stick (forward, back) | A1 | 3 (RA1) | A1 |
| Throttle stick (up, down) | A2 | 4 (RA2) | A2 |
| Yaw stick (turn) | A3 | 5 (RA3) | A3 |
| Outer contacts of every stick | 5V and GND | +5 V and GND | **3.3 V** and GND, never 5 V |
| ARM switch | 2 | 21 (RB0) | B12 |
| MODE switch, side 2 | 3 | 22 (RB1) | B13 |
| MODE switch, side 3 | 6 | 23 (RB2) | B14 |
| CAMERA button | 4 | 24 (RB3) | B15 |
| RESTART button | 5 | 25 (RB4) | A8 |
| RX of the Bluetooth module | 11, through 1 kΩ | 17 (RC6), through 1 kΩ | A9, directly |
| TX of the Bluetooth module | 10 | not connected | not connected |
| Light | on the board | 11 (RC0): LED and 470 Ω to GND | on the board |

- **Switches and buttons** connect the pin to GND. They need no resistor. The middle contact of the MODE switch goes to GND.
- **Arduino and PIC:** also put 2 kΩ between RX of the module and GND. Together with the 1 kΩ it lowers 5 V to the 3.3 V that RX allows.
- **Bluetooth module:** VCC to 5 V, GND to GND.
- **PIC only:** pin 20 to +5 V, pins 8 and 19 to GND, 100 nF between them close to the chip, pin 1 (MCLR) through 10 kΩ to +5 V. Pin 14 stays open. A crystal is not needed.

More voltage must mean right, forward, up and turn right. If a stick works the wrong way round, swap its two outer contacts or use REVERSE in the app.

## Put the program on the board

### Arduino

1. Open `SimulatorController.ino` in the Arduino IDE. Press OK if it offers to make a folder for it.
2. Choose the board and the port, then press **Upload**.

### PIC18F2550

Write `SimulatorController.hex` into the chip with a programmer, for example PICkit and MPLAB IPE. The file contains all chip settings.

To change something, build the `.c` file yourself:

- **MPLAB X with XC8:** new standalone project for your chip, add `SimulatorController.c` to *Source Files*, then Build.
- **SDCC:** `sdcc -mpic16 -p18f2550 --use-non-free SimulatorController.c`

### STM32

Write `SimulatorController.hex` into the chip with STM32CubeProgrammer, in one of two ways:

- **ST-Link:** connect SWDIO, SWCLK, GND and 3.3 V.
- **USB serial adapter with 3.3 V:** set the BOOT0 jumper to 1, connect adapter TX to A10 and adapter RX to A9, press reset, and choose *UART*. Afterwards set BOOT0 back to 0. The Bluetooth module must not be on A9 during this.

To change something, build the `.c` file yourself:

- **build.bat:** install the free *Arm GNU Toolchain* and let its installer add it to the PATH. Then double-click `build.bat`.
- **STM32CubeIDE:** new project for STM32F103C8, project type *Empty*. Replace `main.c` with `SimulatorController.c`. Do not add `startup.c`; the project has its own.
- **Keil:** new project for STM32F103C8 with the *Startup* component. Add only `SimulatorController.c`.

## Settings

They are at the top of each program.

| Setting | Meaning |
| --- | --- |
| `BAUD_RATE` | Speed of the wire to the Bluetooth module. New modules use 9600. The number in the program and in the module must be the same |
| `CRYSTAL_MHZ` | PIC: 0 uses the clock inside the chip; or 4 to 20 for a crystal on the board. STM32: the crystal on the board, 8 on a Blue Pill |

A faster wire gives less delay:

| Baud rate | Stick positions per second |
| --- | --- |
| 9600 | 17 |
| 19200 | 33 |
| 38400 and more | 50 |

57600 is a good choice for all three boards. The STM32 can also use 115200. To change the speed of the module, send it a command from a USB serial adapter. The command depends on the version of the module:

- **HC-05:** hold its button while you switch it on. It then listens at 38400 baud. Send `AT+UART=57600,0,0`.
- **HC-06:** it listens at its present speed while no phone is connected. Send `AT+BAUD7`; newer versions want `AT+UART=57600,0,0`.

## Test without the phone

1. The light flashes once a second while the program runs.
2. Pair the module with a PC and open its serial port in a terminal. Lines like this one must appear, and the numbers must follow the sticks:

```text
UAV1,1,500,500,0,500,0,0,0,0*6B
```

## Connect it to the simulator

1. Open `Assets/StreamingAssets/simulator.env` in a text editor and write `CONTROLLER=RC`. Now all screens show only the interface for the remote control.
2. Prepare the connection:
   - **Phone or tablet:** pair the module in the Android Bluetooth settings. The code is usually 1234 or 0000.
   - **Windows computer with Bluetooth:** pair the module in Windows. Windows makes a COM port for it. If it makes two, the *outgoing* one is right.
   - **Windows computer with a USB serial adapter:** connect GND, and the line that goes to RX of the Bluetooth module to RX of the adapter.
3. Start the simulator and switch the remote control on. The simulator searches for it by itself. The sign **RC** in the main menu gets green bars. A red cross means no signal: press the sign to see the reason.

If several devices are connected, name yours in the settings file:

| Line | Example | Meaning |
| --- | --- | --- |
| `RC_DEVICE=` | `HC-05` | Phone: name of the paired module |
| `RC_PORT=` | `COM5` | Computer: port |
| `RC_BAUD=` | `9600` | Computer: speed of the port, the same as `BAUD_RATE` in the program of the remote control |

### Measure the sticks once

1. In the main menu press the sign **RC**. It opens **CONTROLLER SETUP**. The eight bars must follow the sticks and switches.
2. Choose a stick with **NEXT CHANNEL**, then:
   - hold it at one end and press **SET MINIMUM**,
   - hold it at the other end and press **SET MAXIMUM**,
   - let go and press **SET CENTRE**.
3. A throttle stick without a spring needs no centre. Switches need no measuring.
4. Press **SAVE**.

## Fly with it

| Control | What it does |
| --- | --- |
| Throttle | Drone and VTOL in hover: the middle keeps the height. Aeroplane: engine power |
| ARM | On: the motors may run. Off in the air: a drone that keeps its height does not fall |
| MODE | Middle = mode 1, side 2 = mode 2, side 3 = mode 3 |
| CAMERA | Short press: next camera. Hold it and move the right stick: turn the camera up, down, left and right. When the camera is turned to a side, a short press first brings it back to the front |
| RESTART | Back to the launch pad |

**Before take-off** the simulator checks the switches, as a real aircraft does: ARM must be off and the throttle at rest. Rest means the middle or lower for drones, fully down for aeroplanes. The message **CHECK THE SWITCHES** says what to change.

**Lost signal:** half a second without a signal stops the simulation, and **NO RC SIGNAL** appears. When the signal is back, a flight goes on by itself after one second.

## When something is wrong

The simulator shows its messages in **CONTROLLER SETUP** (press **RC** in the main menu) and at the start of a flight.

| Problem | Check |
| --- | --- |
| Light does not flash | Supply, GND, and whether the program was written. PIC: pin 1 needs its 10 kΩ |
| Light flashes, but the terminal shows nothing or strange characters | `BAUD_RATE` and the speed of the module are different, or RX is on the wrong pin |
| The main menu shows keys or touch sticks instead of the remote control | `CONTROLLER=RC` in `simulator.env`. If the word is not known, the menu says so |
| Phone: "No paired remote control" | Pair the module in the Android settings first |
| Computer: "Searching: all ports" does not end | Pair the module or plug the adapter in. Look up its COM port in the Windows Device Manager and write it in `RC_PORT`. For a USB adapter, `RC_BAUD` must fit |
| Computer: "COM5 cannot be opened" | Another program uses the port, for example the serial monitor of the Arduino IDE. Close it |
| One bar does not move | Wire of that stick. Minimum must be smaller than maximum |
| A stick moves the wrong bar | CHANGE INPUT in Controller Setup, or exchange the wires |
| A stick works the wrong way round | REVERSE in Controller Setup |
| The drone climbs or sinks slowly with the stick released | Measure the centre of the throttle again |
| The aircraft does not start | ARM must be on. Move the throttle to rest once, then up |

**Tested so far:** all three programs were built and ran in chip simulators, and the app's packet reader accepted every packet. On a Windows computer a program that sends the same packets as a remote control flew the simulator: connecting, arming, flying, camera, flight mode, lost signal and restart. The real boards, a real COM port, MPLAB XC8, STM32CubeIDE, Keil, the Bluetooth modules and the phone have not been tested yet.
