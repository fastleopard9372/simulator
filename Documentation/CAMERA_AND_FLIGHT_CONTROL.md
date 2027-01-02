# Camera and flight control: how it works and how to change it

This guide is for changing the numbers by hand. You need Unity and a text editor, no internet.

- [How the parts work together](#how-the-parts-work-together)
- [Read this first](#read-this-first)
- [Camera](#camera)
- [Picture of the camera](#picture-of-the-camera)
- [Flight: numbers without code](#flight-numbers-without-code)
- [Flight: code for all aircraft](#flight-code-for-all-aircraft)
- [Drone](#drone)
- [Plane](#plane)
- [VTOL plane](#vtol-plane)
- [Sticks, keys and touch](#sticks-keys-and-touch)

All script paths start at `Assets/Scripts`.

## How the parts work together

```text
Remote control, keyboard or touch
        |
        v
Input/ControllerInputManager.cs      stick positions ("Channels"), once in each picture
        |
        +--> FlightPhysics/SimulationAircraft.cs     50 times a second: battery, wind, motors on or off
        |        +--> MultirotorSimulation.cs        drone        uses HoverController.cs
        |        +--> FixedWingSimulation.cs         plane        uses WingFlight.cs
        |        +--> VtolSimulation.cs              VTOL plane   uses both
        |
        +--> Camera/PrototypeCameraRig.cs            place and direction of the camera, after the aircraft has moved
                 +--> Camera/CameraPicture.cs        makes the picture look like a real camera
```

The stick positions are in `Input/SimulatorChannels.cs`:

| Value | From | To |
| --- | --- | --- |
| `roll` | -1 left | 1 right |
| `pitch` | -1 back | 1 forward, nose down |
| `yaw` | -1 turn left | 1 turn right |
| `throttle` | 0 down | 1 up. 0.5 is the middle |
| `mode` | below 0.4: mode 1 | 0.4 to 0.8: mode 2, above 0.8: mode 3 |

## Read this first

1. **Make a git commit** or copy the project folder, so you can go back.
2. **Search for the code** under "now" in this guide. Line numbers change, the text does not.
3. Write numbers with a dot and an `f`: `0.12f`, `60f`.
4. Save, go back to Unity and wait. The Console must show no red errors. Then press Play.
5. Change one number at a time, by about 20 to 30 %.

**Some numbers in the scripts are only first values. Changing them there does nothing:**

| Number | Where the real value is |
| --- | --- |
| Everything in `Aircraft/FlightProfile.cs` | The files in `Assets/Resources/Profiles` |
| `fieldOfView`, `followDistance`, `shake` in `PrototypeCameraRig.cs` | The settings menu of the simulator. To fix them in code, see [Fixed lens](#fixed-lens-and-distance) |
| First camera view, and the views of the camera button | `CAMERA=` and `CAMERA_VIEWS=` in `Assets/StreamingAssets/simulator.env` |
| Place of the cameras | **FPV view** and **Belly view** in the aircraft prefab |

## Camera

File: `Camera/PrototypeCameraRig.cs`

What happens in each picture:

1. `Look` adds the movement of the stick to the wanted direction and keeps it inside the limits.
2. `Aim` moves the camera softly to the wanted direction.
3. `Inertia` works out how much the camera is late in a turn, and how much a quick lean tips it.
4. `Place` puts the camera on the aircraft. **Onboard** then uses `Gimbal`, which keeps the picture level. **FPV** is fixed to the aircraft.
5. `Shake` adds the vibration.

### Numbers at the top of the file

| Name | Now | Meaning |
| --- | --- | --- |
| `TiltUp` | 25 | How far the camera looks up, degrees |
| `TiltDown` | 90 | How far it looks down. 90 is straight down |
| `FpvTurn` | 90 | How far FPV turns to each side, degrees |
| `SoftTurn` | 0.16 | Soft start and stop when the pilot turns the camera, seconds. Higher is softer and slower |
| `TurnDelay` | 0.12 | How late the camera follows when the aircraft turns, seconds. 0 = no delay |
| `MostDelay` | 15 | The most it can be behind, degrees |
| `TipOver` | 0.012 | How much the horizon tips in a quick lean. 0 = always level |
| `UsualAngle` | 65 | Field of view that is shown as 1.0x |

A heavier camera with more inertia:

```csharp
// now
private const float TurnDelay = 0.12f;
// new
private const float TurnDelay = 0.2f;
```

### Speed of turning the camera

File: `Input/ControllerInputManager.cs`. For remote control and keyboard.

```csharp
// now
public const float LookSpeed = 60f;
// new
public const float LookSpeed = 90f;
```

For a finger on the touch screen it is `DegreesPerScreen` in `Input/LookArea.cs`.

### Up and down the other way round (remote control)

File: `Input/ControllerInputManager.cs`. Only the minus sign goes away.

```csharp
// now
value.lookDown = -value.pitch * Time.deltaTime * LookSpeed;
// new
value.lookDown = value.pitch * Time.deltaTime * LookSpeed;
```

### Limit for Onboard to the sides

File: `Camera/PrototypeCameraRig.cs`. Now Onboard turns all the way round. New: 120 degrees to each side.

```csharp
// now
wish.x = View == CameraView.Fpv ? Mathf.Clamp(wish.x, -FpvTurn, FpvTurn) : Mathf.DeltaAngle(0f, wish.x);
// new
wish.x = View == CameraView.Fpv ? Mathf.Clamp(wish.x, -FpvTurn, FpvTurn) : Mathf.Clamp(wish.x, -120f, 120f);
```

### Vibration

File: `Camera/PrototypeCameraRig.cs`, in `Shake`.

```csharp
// now
float degrees = shake * ((vibration * 0.12f + Speed01 * 0.1f) * (View == CameraView.Onboard ? 0.25f : 1f) + jolt * jolt * 5f);
// new
float degrees = shake * ((vibration * 0.2f + Speed01 * 0.1f) * (View == CameraView.Onboard ? 0.4f : 1f) + jolt * jolt * 5f);
```

| Number | Meaning |
| --- | --- |
| `vibration * 0.12f` | From the motors, degrees |
| `Speed01 * 0.1f` | From the air at high speed, degrees |
| `0.25f` | How much of it the gimbal of Onboard lets through. 0 = nothing |
| `jolt * jolt * 5f` | Shake after an impact, degrees |

### Level horizon

File: `Camera/PrototypeCameraRig.cs`. The gimbal keeps Onboard level up to a lean of 50 degrees. Beyond that it leans more and more with the aircraft. The number 50 is there twice; change both. The number 130 is 180 minus 50.

```csharp
// now
return size <= 50f ? lean : Mathf.Sign(lean) * 50f * (180f - size) / 130f;
// new
return size <= 35f ? lean : Mathf.Sign(lean) * 35f * (180f - size) / 145f;
```

### Fixed lens and distance

File: `UI/SimulatorSession.cs`, in `ApplyCameraSettings`. The settings menu then no longer changes these two values.

```csharp
// now
CameraRig.fieldOfView = SimulatorSettings.FieldOfView;
CameraRig.followDistance = SimulatorSettings.FollowDistance;
// new
CameraRig.fieldOfView = 70f;
CameraRig.followDistance = 8f;
```

Onboard has a longer lens than the other views. This is `onboardLens` in `PrototypeCameraRig.cs`: 0.8 means 0.8 times the angle. Smaller = more zoom.

```csharp
// now
public float onboardLens = 0.8f;
// new
public float onboardLens = 0.6f;
```

## Picture of the camera

File: `Camera/CameraPicture.cs`. `PrototypeCameraRig` calls this function in each picture:

```csharp
public void Show(float vibration, float distance, float height)
```

| Value | Meaning | Used for |
| --- | --- | --- |
| `vibration` | 0 to 1, power of the motors | Wobbling picture |
| `distance` | Metres from the launch pad | Weak video |
| `height` | Metres above the ground | Weak video begins earlier below 40 m |

`Show` calls four parts: `Expose` (brightness, shutter time, ISO), `Move` (motion blur, wobble), `Receive` (video link), and at the end the shader draws the picture.

| Name | Now | Meaning |
| --- | --- | --- |
| `DayShutter` | 1/1000 | Shutter time in full daylight, seconds |
| `LongestShutter`, `ShortestShutter` | 1/50, 1/4000 | Limits of the shutter time |
| `Adapt` | 2.5 | How fast the brightness adapts. Higher is faster |
| `MostIso` | 6400 | Highest ISO at night |

**Without code:** select `OnboardPicture` or `FpvPicture` in `Assets/Resources/Effects` and move the sliders.

**In code:** a value set here wins over the slider. Add lines like these:

```csharp
// now
noise = Noise();
// new
noise = Noise();
if (onboard != null) { onboard.SetFloat("_Range", 8000f); onboard.SetFloat("_Shutter", 0.5f); }
if (fpv != null) fpv.SetFloat("_Range", 6000f);
```

| Name | Meaning | Name | Meaning |
| --- | --- | --- | --- |
| `_Bend` | Bent lines | `_Exposure` | How much the brightness adapts |
| `_Edge` | Dark corners | `_Night` | How much brighter the night gets |
| `_Fringe` | Colour fringes | `_Shutter` | Motion blur |
| `_Glare` | Glare of the sun | `_Rolling` | Leaning picture in fast turns |
| `_Contrast` | Contrast | `_Jello` | Wobble from the motors |
| `_Colour` | Strength of the colours | `_Range` | Good video up to, metres |
| `_Grain` | Noise | `_Analog` | 0 = blocks, 1 = lines and snow |

## Flight: numbers without code

Try this first. Select a file in `Assets/Resources/Profiles` and change it in the Inspector. Each aircraft has its own file, and changes also work during a flight (only Mass needs a new flight). [How it flies](../HOW_TO_EDIT.md#how-it-flies) explains every value.

| Value | Camera Drone `D01` | Survey Plane `A01` | VTOL Plane `A04` |
| --- | --- | --- | --- |
| Mass | 1.2 | 2.0 | 2.9 |
| Max Thrust | 22.8 | 22 | 31 |
| Motor Response | 2.4 | 1.4 | 1.4 |
| Max Speed | 10 | not used | 8, hover |
| Max Tilt | 28 | not used | not used, see `HoverTilt` |
| Climb Speed | 4 | 4 | 3 |
| Sink Speed | 3 | not used | 2.5, hover |
| Turn Rate | 90 | not used | 60, hover |
| Max Bank | not used | 45 | 45 |
| Pitch and Roll Torque | 3 | 3 | 3 |
| Yaw Torque | 2 | 1.3 | 1.3 |
| Stability Torque | 4 | not used | 1.5, hover |
| Lift Coefficient | not used | 0.09 | 0.12 |
| Stall Speed | not used | 8 | 8 |
| Drag Coefficient | 0.4 | 0.042 | 0.042 |
| Crash Speed | 7 | 10 | 10 |

| I want | Change |
| --- | --- |
| A faster drone | Max Speed 15 and Max Tilt 35 |
| A calmer drone | Max Speed 6, Max Tilt 18, Turn Rate 50 |
| A plane that turns tighter | Max Bank 55 |
| A plane that takes off slower | Lift Coefficient 0.12 |
| A plane with a higher top speed | Max Thrust 28 |

## Flight: code for all aircraft

File: `FlightPhysics/SimulationAircraft.cs`. `FixedUpdate` runs 50 times a second. It measures the ground, chooses the flight mode, uses the battery and then calls `Fly` of the aircraft.

### Dead zone and feeling of the sticks

File: `FlightPhysics/HoverController.cs`. Used by all aircraft.

`0.05f` and `0.95f` are the dead zone in the middle; together they must be 1. `0.65f` and `0.35f` are the steering near the middle; together they must be 1 too. A smaller first number is gentler in the middle.

```csharp
// now
float size = Mathf.Clamp01((Mathf.Abs(value) - 0.05f) / 0.95f);
return Mathf.Sign(value) * size * (0.65f + 0.35f * size * size);
// new
float size = Mathf.Clamp01((Mathf.Abs(value) - 0.08f) / 0.92f);
return Mathf.Sign(value) * size * (0.45f + 0.55f * size * size);
```

### Motors stop after landing

File: `FlightPhysics/SimulationAircraft.cs`. Drone and VTOL: seconds on the ground with the throttle stick held down.

```csharp
// now
if (landedSeconds > 0.7f) motorsOn = false;
// new
if (landedSeconds > 1.5f) motorsOn = false;
```

## Drone

Files: `FlightPhysics/MultirotorSimulation.cs` (modes, motors) and `FlightPhysics/HoverController.cs` (flight controller).

| Mode | Right stick | Throttle stick |
| --- | --- | --- |
| 1 GPS HOLD | Sets the **speed**. Released: brakes and stays in its place | Sets the climbing speed. Middle: keeps the height |
| 2 STABILIZED | Sets the **lean**. Released: level, but drifts on | As in mode 1 |
| 3 MANUAL | Sets how fast it **rolls over**. Released: stays the way it is | Sets the motor power |

What happens: `HoldHeight` works out the lift, `Move` the sideways push, `Steer` leans the drone for this push, and `Fly` gives power to the motors.

### Fixed speed and lean in code

File: `FlightPhysics/MultirotorSimulation.cs`. The profile is then no longer used for these two values.

```csharp
// now
pilot.Move(body, profile, new Vector2(c.roll, c.pitch), gps, profile.maxSpeed, gps ? profile.maxTilt : profile.maxTilt * 1.15f, drag);
// new
pilot.Move(body, profile, new Vector2(c.roll, c.pitch), gps, 15f, gps ? 35f : 40f, drag);
```

### Softer braking and starting

File: `FlightPhysics/HoverController.cs`, in `Move`. `2f` is how hard it goes to the wanted speed. `20f` is how fast the lean may change.

```csharp
// now
push = (wanted - speed) * 2f - Vector3.ProjectOnPlane(airDrag, Vector3.up) * 0.9f / p.mass;
// new
push = (wanted - speed) * 1.3f - Vector3.ProjectOnPlane(airDrag, Vector3.up) * 0.9f / p.mass;
```

```csharp
// now
Push = Vector3.MoveTowards(Push, Vector3.ClampMagnitude(push, limit), Time.fixedDeltaTime * 20f);
// new
Push = Vector3.MoveTowards(Push, Vector3.ClampMagnitude(push, limit), Time.fixedDeltaTime * 12f);
```

### Slower just before landing

File: `FlightPhysics/HoverController.cs`, in `HoldHeight`. `0.6f` is the sinking speed at the ground in m/s, `0.7f` is what is added for each metre of height.

```csharp
// now
climb = stick > 0f ? stick * p.climbSpeed : stick * Mathf.Min(p.sinkSpeed, 0.6f + groundDistance * 0.7f);
// new
climb = stick > 0f ? stick * p.climbSpeed : stick * Mathf.Min(p.sinkSpeed, 0.4f + groundDistance * 0.5f);
```

### Faster flips in mode 3

File: `FlightPhysics/HoverController.cs`, in `SteerManually`. The three numbers `1.3f` are for pitch, yaw and roll.

```csharp
// now
-Stick(c.roll) * p.rollTorque * 1.3f);
// new
-Stick(c.roll) * p.rollTorque * 2f);
```

## Plane

Files: `FlightPhysics/FixedWingSimulation.cs` (engine) and `FlightPhysics/WingFlight.cs` (wing, tail, autopilot, wheels).

| Mode | Right stick left and right | Right stick forward and back | Throttle stick |
| --- | --- | --- | --- |
| 1 ASSISTED | Bank. Released: level | Climbs or sinks | Engine power. Above the middle it also climbs, below it sinks |
| 2 STABILIZED | Bank, a little stronger | Angle of the nose | Engine power |
| 3 MANUAL | Speed of rolling | Speed of the nose | Engine power |

What happens: `AddForces` gives lift, drag and stall. `Steer` turns the plane. On the ground, `Roll` steers and brakes.

Takeoff speed in m/s = square root of (Mass x 9.81 / Lift Coefficient). For the Survey Plane: 14.8 m/s.

### Climbing and sinking in mode 1

File: `FlightPhysics/WingFlight.cs`, in `Steer`. `1.5f` is the stick, `0.75f` the throttle. Both are multiplied by Climb Speed of the profile.

```csharp
// now
float climb = -pitch * p.climbSpeed * 1.5f + power * p.climbSpeed * 0.75f;
// new
float climb = -pitch * p.climbSpeed * 2f + power * p.climbSpeed * 0.5f;
```

### Throttle that keeps the height in mode 1

```csharp
// now
private const float LevelThrottle = 0.5f;
// new
private const float LevelThrottle = 0.6f;
```

### How quickly it banks

File: `FlightPhysics/WingFlight.cs`. `2.6f` is how hard it goes to the wanted bank, `1.6f` the fastest rolling in radians per second (1 radian = 57 degrees).

```csharp
// now
Mathf.Clamp(-(roll * limit - bank) * 2.6f, -1.6f, 1.6f));
// new
Mathf.Clamp(-(roll * limit - bank) * 2f, -1.1f, 1.1f));
```

### Mode 2 and mode 3

`0.55f` is the angle of the nose with the stick at its end, in radians. In mode 3 the numbers are the turning speeds of nose, rudder and roll, in radians per second.

```csharp
// now
} else climbAngle = -pitch * 0.55f;
// new
} else climbAngle = -pitch * 0.4f;
```

```csharp
// now
wanted = new Vector3(pitch * 1.5f, yaw * 0.6f, -roll * 2.4f);
// new
wanted = new Vector3(pitch * 1.2f, yaw * 0.6f, -roll * 1.8f);
```

### Stall

The wing loses its lift when the angle to the air is larger than this. 0.28 radians is 16 degrees.

```csharp
// now
private const float StallAngle = 0.28f;
// new
private const float StallAngle = 0.32f;
```

### Brakes

In `Roll`. The brakes work with the throttle closed. `2.2f` is the strongest braking in m/s for each second.

```csharp
// now
float brake = c.throttle < 0.04f ? Mathf.Clamp(speed.z * 3f, -2.2f, 2.2f) : 0f;
// new
float brake = c.throttle < 0.04f ? Mathf.Clamp(speed.z * 3f, -3.5f, 3.5f) : 0f;
```

## VTOL plane

File: `FlightPhysics/VtolSimulation.cs`. Mode 1 hovers like the drone. Modes 2 and 3 fly like the plane. `WingShare` runs from 0 (the lift propellers carry) to 1 (the wing carries).

Strongest lean while hovering, in degrees:

```csharp
// now
private const float HoverTilt = 11f;
// new
private const float HoverTilt = 15f;
```

Change from lift propellers to wing. The numbers are parts of the takeoff speed. A higher second number is safer: the lift propellers help longer.

```csharp
// now
WingShare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.95f, wing.Speed / profile.TakeoffSpeed));
// new
WingShare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.05f, wing.Speed / profile.TakeoffSpeed));
```

Lowest power of the rear propeller while it speeds up, 0 to 1:

```csharp
// now
else engine = Mathf.Max(c.throttle, WingShare < 0.98f ? 0.85f : 0f);
// new
else engine = Mathf.Max(c.throttle, WingShare < 0.98f ? 1f : 0f);
```

## Sticks, keys and touch

### A stick works the wrong way round

Remote control: open **Controller Setup** and use **Reverse** for this channel. No code is needed.

For every controller, in code: `Input/ControllerInputManager.cs`, in `Update`. For another stick write `value.roll` or `value.yaw`. This also turns round the camera movement with this stick.

```csharp
// now
SimulatorChannels value = provider.Read();
// new
SimulatorChannels value = provider.Read();
value.pitch = -value.pitch;
```

### Time until the CAMERA button turns the camera

File: `Input/ControllerInputManager.cs`. A shorter press changes the view.

```csharp
// now
private const float LongPress = 0.3f;
// new
private const float LongPress = 0.5f;
```

### Keyboard

File: `Input/KeyboardInputProvider.cs`. `PushSeconds` and `ReturnSeconds` say how fast the pretend sticks move. The first key is the negative direction, the second key the positive one.

```csharp
// now
value.lookRight = Keys(KeyCode.F, KeyCode.H) * look;
value.lookDown = Keys(KeyCode.T, KeyCode.G) * look;
// new
value.lookRight = Keys(KeyCode.Keypad4, KeyCode.Keypad6) * look;
value.lookDown = Keys(KeyCode.Keypad8, KeyCode.Keypad2) * look;
```

### Remote control

`Input/CalibrationProfile.cs` turns the numbers of the remote control (0 to 1000) into stick positions. Dead zone, sensitivity and smoothing are changed in **Controller Setup** and saved on the device. The numbers in the script are only first values.
