# Bluetooth simulator protocol

This protocol is exclusively for a virtual civilian flight simulator. It does not command a real aircraft.

Transport: Bluetooth Classic SPP, 9600 baud at the module's serial side in the Arduino example. Each packet is ASCII and ends with a single LF (`\n`). No CR is allowed. Maximum packet length is 96 bytes. Send approximately 50 packets per second.

```text
UAV1,sequence,ch1,ch2,ch3,ch4,ch5,ch6,ch7,ch8*CC\n
UAV1,1,500,500,0,500,0,0,0,0*6B\n
```

- `UAV1` is the version marker. Future revisions must use a new marker.
- `sequence` is unsigned decimal 0..65535 and wraps to 0.
- Each channel is unsigned decimal 0..1000. CH1 roll, CH2 pitch, CH3 throttle, CH4 yaw, CH5 arm, CH6 mode, CH7 camera, CH8 auxiliary.
- `CC` is two hexadecimal digits. XOR the ASCII bytes from `U` through the last channel digit, excluding `*` and LF.
- Missing, malformed, out-of-range, oversized, or bad-checksum packets are discarded. The latest valid packet is delivered to Unity.
- Duplicate sequence values do not refresh the Unity signal timer. The simulator marks signal lost after 500 ms without a fresh valid packet and pauses physics. Resume requires a fresh signal, disarm and low throttle.

Input mapping, per-channel min/center/max, reversing, dead zone, sensitivity, smoothing and Mode 1/2 touchscreen layout are configurable in Controller Setup (scene `ControllerLab`) and saved with PlayerPrefs. Hardware channel order can vary; map each logical channel to its source channel. Mode 1/2 changes the two virtual stick vertical-axis assignments; hardware mapping remains explicit.
