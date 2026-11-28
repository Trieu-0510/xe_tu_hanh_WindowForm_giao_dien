---
type: community
cohesion: 0.33
members: 6
---

# HTTP Vehicle Lifecycle

**Cohesion:** 0.33 - loosely connected
**Members:** 6 nodes

## Members
- [[.ApplyVehicleStatus()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.FlushLatestCommandAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.FlushLatestSpeedAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.PollVehicleStatusAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.PumpHttpAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs
- [[.SendHeartbeatAsync()]] - code - D:\XETUHANHNHOM12\Form1.Http.cs

## Live Query (requires Dataview plugin)

```dataview
TABLE source_file, type FROM #community/HTTP_Vehicle_Lifecycle
SORT file.name ASC
```

## Connections to other communities
- 7 edges to [[_COMMUNITY_HTTP Vehicle Lifecycle]]
- 2 edges to [[_COMMUNITY_HTTP Vehicle Lifecycle]]

## Top bridge nodes
- [[.PumpHttpAsync()]] - degree 7, connects to 2 communities
- [[.ApplyVehicleStatus()]] - degree 3, connects to 2 communities
- [[.PollVehicleStatusAsync()]] - degree 3, connects to 1 community
- [[.FlushLatestCommandAsync()]] - degree 2, connects to 1 community
- [[.FlushLatestSpeedAsync()]] - degree 2, connects to 1 community