---
type: community
cohesion: 0.80
members: 5
---

# Serial Command Dispatch

**Cohesion:** 0.80 - tightly connected
**Members:** 5 nodes

## Members
- [[.AppendLog()]] - code - D:\XETUHANHNHOM12\Form1.cs
- [[.BtnConnect_Click()]] - code - D:\XETUHANHNHOM12\Form1.cs
- [[.SendMotorCommand()]] - code - D:\XETUHANHNHOM12\Form1.cs
- [[.SetOperationMode()]] - code - D:\XETUHANHNHOM12\Form1.cs
- [[.SimulateTrafficSign()]] - code - D:\XETUHANHNHOM12\Form1.cs

## Live Query (requires Dataview plugin)

```dataview
TABLE source_file, type FROM #community/Serial_Command_Dispatch
SORT file.name ASC
```

## Connections to other communities
- 8 edges to [[_COMMUNITY_Serial Control Interface]]
- 1 edge to [[_COMMUNITY_Simulated Distance Handling]]

## Top bridge nodes
- [[.SendMotorCommand()]] - degree 8, connects to 2 communities
- [[.AppendLog()]] - degree 6, connects to 1 community
- [[.SetOperationMode()]] - degree 4, connects to 1 community
- [[.SimulateTrafficSign()]] - degree 4, connects to 1 community
- [[.BtnConnect_Click()]] - degree 3, connects to 1 community