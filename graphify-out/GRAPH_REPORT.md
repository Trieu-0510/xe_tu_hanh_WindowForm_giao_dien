# Graph Report - D:\XETUHANHNHOM12  (2026-11-28)

## Corpus Check
- Code-only runtime source graph; YAML values, test fixtures, guides and build outputs are excluded. Settings schema is represented by the typed configuration classes.

## Summary
- 138 nodes · 212 edges · 15 communities detected
- Extraction: 60% EXTRACTED · 40% INFERRED · 0% AMBIGUOUS · INFERRED: 85 edges (avg confidence: 0.5)
- Token cost: 0 input · 0 output

## God Nodes (most connected - your core abstractions)
1. `Form1` - 38 edges
2. `Form1` - 22 edges
3. `Form1` - 12 edges
4. `TrafficSignDetector` - 12 edges
5. `VehicleHttpService` - 8 edges
6. `WebcamService` - 7 edges
7. `AppConfiguration.cs` - 5 edges
8. `AppConfiguration` - 4 edges
9. `Form1` - 4 edges
10. `ConfigurationStore` - 3 edges

## Surprising Connections (you probably didn't know these)
- None detected - all connections are within the same source files.

## Communities

### Community 0 - "Dedicated Button Handlers"
Cohesion: 0.14
Nodes (1): Form1

### Community 1 - "Configured HTTP Lifecycle"
Cohesion: 0.17
Nodes (2): Form1.Http.cs, Form1

### Community 2 - "Local Sign Recognition"
Cohesion: 0.21
Nodes (3): TrafficSignDetector.cs, SignStabilityGate, TrafficSignDetector

### Community 3 - "Configured Webcam And AUTO"
Cohesion: 0.29
Nodes (2): Form1.Camera.cs, Form1

### Community 4 - "Configured HTTP Transport"
Cohesion: 0.2
Nodes (4): VehicleHttpService.cs, CommandReply, VehicleHttpService, VehicleStatus

### Community 5 - "Validated YAML Settings"
Cohesion: 0.31
Nodes (6): AppConfiguration.cs, AppConfiguration, CameraConfiguration, ConnectionConfiguration, MotorConfiguration, RecognitionConfiguration

### Community 6 - "Configured Capture Worker"
Cohesion: 0.36
Nodes (2): WebcamService.cs, WebcamService

### Community 7 - "Dedicated Button Handlers"
Cohesion: 0.33
Nodes (0): 

### Community 8 - "Dedicated Button Handlers"
Cohesion: 0.4
Nodes (0): 

### Community 9 - "Configuration To Interface Binding"
Cohesion: 0.5
Nodes (2): Form1.Configuration.cs, Form1

### Community 10 - "Named Designer Event Bindings"
Cohesion: 0.4
Nodes (3): Form1.Designer.cs, Form1, XeTuHanh4WD_Nhom12

### Community 11 - "Application Startup"
Cohesion: 0.5
Nodes (3): Program.cs, Program, XETUHANHNHOM12

### Community 12 - "Atomic YAML Persistence"
Cohesion: 0.67
Nodes (2): ConfigurationStore.cs, ConfigurationStore

### Community 13 - "Dedicated Button Handlers"
Cohesion: 1.0
Nodes (2): Form1.cs, XeTuHanh4WD_Nhom12

### Community 14 - "Dedicated Button Handlers"
Cohesion: 1.0
Nodes (0): 

## Knowledge Gaps
- **14 isolated node(s):** `ConnectionConfiguration`, `CameraConfiguration`, `MotorConfiguration`, `RecognitionConfiguration`, `ConfigurationStore.cs` (+9 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **Thin community `Dedicated Button Handlers`** (2 nodes): `Form1.cs`, `XeTuHanh4WD_Nhom12`
  Too small to be a meaningful cluster - may be noise or needs more connections extracted.
- **Thin community `Dedicated Button Handlers`** (2 nodes): `.TrkSimDistance_Scroll()`, `.UpdateUltrasonicDistance()`
  Too small to be a meaningful cluster - may be noise or needs more connections extracted.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Form1` connect `Dedicated Button Handlers` to `Dedicated Button Handlers`, `Dedicated Button Handlers`, `Dedicated Button Handlers`, `Dedicated Button Handlers`?**
  _High betweenness centrality (0.062) - this node is a cross-community bridge._
- **What connects `ConnectionConfiguration`, `CameraConfiguration`, `MotorConfiguration` to the rest of the system?**
  _14 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dedicated Button Handlers` be split into smaller, more focused modules?**
  _Cohesion score 0.14 - nodes in this community are weakly interconnected._
## YAML configuration and dedicated button events
config.yml is copied beside the executable on build/publish and loaded on startup through typed, validated YamlDotNet serialization. It supplies ESP32 URL, request/heartbeat/status/recovery timing, webcam index/resolution/FPS/poll timing, PWM range/current value and recognition stability. IP, PWM and camera selection changes persist to YAML; a legacy IP text file is only used for first-time import if YAML is absent. Invalid YAML is preserved while runtime defaults are used without overwriting the bad file. Writes use a temporary file and replacement.

All 14 buttons have unique Click methods in Form1.cs, explicitly wired in Designer. Each drive button also has its own MouseDown, MouseUp and MouseCaptureChanged methods. The old shared event handlers and Form1.Events.cs were removed. Mouse Click does not duplicate movement after release; keyboard/accessibility Click is a short 150 ms pulse protected against stopping newer commands. Visual layout properties remain unchanged. Camera/configuration partial files are marked Code, not separate Forms.

Validation: Debug/Release builds passed with no warnings/errors; 200 checks passed, including YAML round-trip, malformed/duplicate/unknown/null settings, atomic-save validation, UI values loaded from YAML, unique Designer Click bindings for every button, hold/release, keyboard pulse interactions, and existing camera/PWM/HTTP/failsafe/reconnect tests. No physical car movement or direct Visual Studio Designer double-click was exercised by these tests. No ESP32 firmware changes were made for this task.
