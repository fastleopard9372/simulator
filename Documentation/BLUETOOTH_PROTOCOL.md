# Bluetooth simulator protocol

This protocol is exclusively for a virtual civilian flight simulator. It does not command a real aircraft.

Transport: Bluetooth Classic SPP on Android; on Windows a COM port (paired Bluetooth module or USB serial adapter, 8 data bits, no parity, 1 stop bit). The simulator only listens and never sends. Each packet is ASCII and ends with a single LF (`\n`). No CR is allowed. Maximum packet length is 96 bytes; the programs in `Firmware` send up to 54.

How often to send depends on the speed of the serial line to the Bluetooth module. A line that is asked for more than it can carry falls behind, and the aircraft then reacts late.

| Baud rate | One packet every | Packets per second |
| --- | --- | --- |
| 9600 | 60 ms | 17 |
| 19200 | 30 ms | 33 |
| 38400 and more | 20 ms | 50 |

```text
UAV1,sequence,ch1,ch2,ch3,ch4,ch5,ch6,ch7,ch8*CC\n
UAV1,1,500,500,0,500,0,0,0,0*6B\n
```

- `UAV1` is the version marker. Future revisions must use a new marker.
- `sequence` is unsigned decimal 0..65535 and wraps to 0.
- Each channel is unsigned decimal 0..1000; see the table below.
- `CC` is two hexadecimal digits. XOR the ASCII bytes from `U` through the last channel digit, excluding `*` and LF.
- Missing, malformed, out-of-range, oversized, or bad-checksum packets are discarded. The latest valid packet is delivered to Unity.
- Duplicate sequence values do not refresh the Unity signal timer. The simulator marks signal lost after 500 ms without a fresh valid packet and pauses physics.
- During a flight the simulation goes on by itself after one second of steady signal. On the ground it also needs ARM off and the throttle at rest: at most 56 % while its middle keeps the height, otherwise at most 6 %.

| Channel | Meaning | 0 | 500 | 1000 |
| --- | --- | --- | --- | --- |
| CH1 | Roll stick | left | middle | right |
| CH2 | Pitch stick | pulled back, nose up | middle | pushed forward, nose down |
| CH3 | Throttle stick | down | keeps the height, or half power | up |
| CH4 | Yaw stick | turn left | middle | turn right |
| CH5 | ARM switch | off | | on |
| CH6 | MODE switch | mode 1 | mode 2 | mode 3 |
| CH7 | CAMERA button | released | | pressed |
| CH8 | RESTART button | released | | pressed |

Mode 2 is every value above 400 and mode 3 every value above 800. CH5 and CH8 switch at 500, CH7 at 700. CH7 released within 0.3 s shows the next camera, or turns a camera that looks to a side back to the front; held longer, the pitch and roll sticks turn the camera instead of the aircraft.

Input mapping, minimum, centre and maximum of each channel, reversing, dead zone, sensitivity, smoothing and Mode 1/2 touchscreen layout are configurable in Controller Setup (scene `ControllerLab`) and saved with PlayerPrefs. Only the four sticks are smoothed; buttons and switches act at once. Hardware channel order can vary; map each logical channel to its source channel. Mode 1/2 changes the two virtual stick vertical-axis assignments; hardware mapping remains explicit.
