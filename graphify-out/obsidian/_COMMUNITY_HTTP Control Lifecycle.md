---
type: community
cohesion: 0.40
members: 5
---

# HTTP Control Lifecycle

**Cohesion:** 0.40 - moderately connected
**Members:** 5 nodes

## Members
- [[.ApplyVehicleStatus()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.FlushLatestCommandAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.PollVehicleStatusAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.PumpHttpAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.SendHeartbeatAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs

## Live Query (requires Dataview plugin)

```dataview
TABLE source_file, type FROM #community/HTTP_Control_Lifecycle
SORT file.name ASC
```

## Connections to other communities
- 6 edges to [[_COMMUNITY_HTTP Control Lifecycle]]
- 2 edges to [[_COMMUNITY_HTTP Control Lifecycle]]

## Top bridge nodes
- [[.PumpHttpAsync()]] - degree 6, connects to 2 communities
- [[.ApplyVehicleStatus()]] - degree 3, connects to 2 communities
- [[.PollVehicleStatusAsync()]] - degree 3, connects to 1 community
- [[.FlushLatestCommandAsync()]] - degree 2, connects to 1 community
- [[.SendHeartbeatAsync()]] - degree 2, connects to 1 community