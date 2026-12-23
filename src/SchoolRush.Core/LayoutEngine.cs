namespace SchoolRush.Core;

public static class LayoutEngine
{
    public static List<GridCoord> GetWhiteboardConeTiles(FurnitureItem board)
    {
        var (dx, dy) = Constants.DirectionVector(board.Facing);
        var px = -dy;
        var py = dx;
        var tiles = new List<GridCoord>();
        for (var step = 1; step <= 4; step++)
        {
            var halfWidth = step <= 2 ? 1 : 2;
            for (var offset = -halfWidth; offset <= halfWidth; offset++)
            {
                var tx = board.X + dx * step + px * offset;
                var ty = board.Y + dy * step + py * offset;
                if (InRoomBounds(tx, ty))
                {
                    tiles.Add(new GridCoord(tx, ty));
                }
            }
        }
        return tiles;
    }

    public static List<GridCoord> GetFanLaneTiles(FurnitureItem fan)
    {
        var (dx, dy) = Constants.DirectionVector(fan.Facing);
        var px = -dy;
        var py = dx;
        var tiles = new List<GridCoord>();
        for (var step = 1; step <= 4; step++)
        {
            var halfWidth = step == 1 ? 0 : 1;
            for (var offset = -halfWidth; offset <= halfWidth; offset++)
            {
                var tx = fan.X + dx * step + px * offset;
                var ty = fan.Y + dy * step + py * offset;
                if (InRoomBounds(tx, ty))
                {
                    tiles.Add(new GridCoord(tx, ty));
                }
            }
        }
        return tiles;
    }

    public static FurnitureItem? FindBlockingDivider(GridCoord a, GridCoord b, IReadOnlyList<FurnitureItem> dividers)
    {
        var pairDist = Dist(a, b);
        foreach (var div in dividers)
        {
            var p = new GridCoord(div.X, div.Y);
            if (PointNearSegment(p, a, b))
            {
                return div;
            }
            if (pairDist <= 1.5f && Dist(p, a) <= 1.45f && Dist(p, b) <= 1.45f)
            {
                return div;
            }
        }
        return null;
    }

    public static LayoutAnalysis AnalyzeClassroomLayout(
        RoomSide side,
        IReadOnlyList<FurnitureItem> furniture,
        IReadOnlyList<StudentState> studentsInRoom,
        DailyForecast forecast)
    {
        var studentMap = studentsInRoom.ToDictionary(s => s.Id);
        var desks = furniture.Where(f => f.Type == FurnitureType.Desk).ToList();
        var boards = furniture.Where(f => f.Type == FurnitureType.Whiteboard).ToList();
        var bookshelves = furniture.Where(f => f.Type == FurnitureType.Bookshelf).ToList();
        var plants = furniture.Where(f => f.Type == FurnitureType.Plant).ToList();
        var espressos = furniture.Where(f => f.Type == FurnitureType.Espresso).ToList();
        var fans = furniture.Where(f => f.Type == FurnitureType.Fan).ToList();
        var dividers = furniture.Where(f => f.Type == FurnitureType.Divider).ToList();
        var benches = furniture.Where(f => f.Type == FurnitureType.Bench).ToList();

        var analysis = new LayoutAnalysis();
        foreach (var desk in desks)
        {
            analysis.DeskModifiers[desk.Id] = new DeskModifier();
        }

        var coneKeySet = new HashSet<string>();
        foreach (var board in boards)
        {
            var cone = GetWhiteboardConeTiles(board);
            foreach (var tile in cone)
            {
                var key = $"{tile.X},{tile.Y}";
                if (coneKeySet.Add(key))
                {
                    analysis.WhiteboardConeTiles.Add(tile);
                }
            }
            foreach (var desk in desks)
            {
                if (!cone.Any(t => t.X == desk.X && t.Y == desk.Y))
                {
                    continue;
                }
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var student);
                var bonus = (int)MathF.Round(10 * forecast.BoardBonusMult);
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"wb_{board.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.Whiteboard,
                    From = new GridCoord(board.X, board.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = bonus,
                    Label = $"Whiteboard -> {student?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].MasteryMult += 0.22f * forecast.BoardBonusMult;
            }
        }

        foreach (var shelf in bookshelves)
        {
            foreach (var desk in desks)
            {
                if (Dist(shelf, desk) > 2.3f) continue;
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var student);
                var bonus = (int)MathF.Round(8 * forecast.BookshelfBonusMult);
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"bk_{shelf.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.Bookshelf,
                    From = new GridCoord(shelf.X, shelf.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = bonus,
                    Label = $"Bookshelf -> {student?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].MasteryMult += 0.16f * forecast.BookshelfBonusMult;
            }
        }

        foreach (var plant in plants)
        {
            foreach (var desk in desks)
            {
                if (Dist(plant, desk) > 2.3f) continue;
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var student);
                var bonus = (int)MathF.Round(7 * forecast.PlantCalmMult);
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"pl_{plant.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.Plant,
                    From = new GridCoord(plant.X, plant.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = bonus,
                    Label = $"Plant calm -> {student?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].CalmRate += 2.4f * forecast.PlantCalmMult;
            }
        }

        foreach (var esp in espressos)
        {
            foreach (var desk in desks)
            {
                if (Dist(esp, desk) > 2.3f) continue;
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var student);
                var bonus = (int)MathF.Round(7 * forecast.EspressoEnergyMult);
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"es_{esp.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.Espresso,
                    From = new GridCoord(esp.X, esp.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = bonus,
                    Label = $"Snack boost -> {student?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].EnergyRate += 2.2f * forecast.EspressoEnergyMult;
            }
        }

        var fanKeySet = new HashSet<string>();
        foreach (var fan in fans)
        {
            var lane = GetFanLaneTiles(fan);
            foreach (var tile in lane)
            {
                if (fanKeySet.Add($"{tile.X},{tile.Y}"))
                {
                    analysis.FanLaneTiles.Add(tile);
                }
            }
            foreach (var desk in desks)
            {
                if (!lane.Any(t => t.X == desk.X && t.Y == desk.Y)) continue;
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var student);
                var isSleepy = student?.Trait == StudentTrait.Sleepyhead;
                var bonus = isSleepy ? 14 : 6;
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"fan_{fan.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.Fan,
                    From = new GridCoord(fan.X, fan.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = bonus,
                    Label = isSleepy
                        ? $"Anti-Nap Fan -> {student!.Name} (Wide Awake!)"
                        : $"Anti-Nap Fan -> {student?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].AntiNap = true;
                analysis.DeskModifiers[desk.Id].EnergyRate += 1.0f;
            }
        }

        var overachieverDesks = desks.Where(d =>
            d.AssignedStudentId != null &&
            studentMap.TryGetValue(d.AssignedStudentId, out var st) &&
            st.Trait == StudentTrait.Overachiever).ToList();
        var strugglerDesks = desks.Where(d =>
            d.AssignedStudentId != null &&
            studentMap.TryGetValue(d.AssignedStudentId, out var st) &&
            st.Trait == StudentTrait.Struggler).ToList();

        foreach (var oaDesk in overachieverDesks)
        {
            var oaStudent = studentMap[oaDesk.AssignedStudentId!];
            foreach (var stDesk in strugglerDesks)
            {
                var stStudent = studentMap[stDesk.AssignedStudentId!];
                if (Dist(oaDesk, stDesk) > 2.1f) continue;
                var midX = (oaDesk.X + stDesk.X) / 2f;
                var midY = (oaDesk.Y + stDesk.Y) / 2f;
                var boostedByBench = benches.Any(b =>
                    Dist(b, oaDesk) <= 2.2f || Dist(b, stDesk) <= 2.2f || DistF(b.X, b.Y, midX, midY) <= 2.0f);
                var bonus = boostedByBench ? 32 : 16;
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"tut_{oaDesk.Id}_{stDesk.Id}",
                    Kind = boostedByBench ? SynergyLinkKind.TutoringBench : SynergyLinkKind.Tutoring,
                    From = new GridCoord(oaDesk.X, oaDesk.Y),
                    To = new GridCoord(stDesk.X, stDesk.Y),
                    Bonus = bonus,
                    Label = boostedByBench
                        ? $"{oaStudent.Name} -> {stStudent.Name} (2x Study Buddy Bench!)"
                        : $"{oaStudent.Name} tutors {stStudent.Name}"
                });
                analysis.DeskModifiers[stDesk.Id].MasteryMult += boostedByBench ? 0.56f : 0.28f;
                analysis.DeskModifiers[oaDesk.Id].MasteryMult += boostedByBench ? 0.14f : 0.06f;
            }
        }

        foreach (var bench in benches)
        {
            foreach (var desk in desks)
            {
                if (Dist(bench, desk) > 1.6f) continue;
                studentMap.TryGetValue(desk.AssignedStudentId ?? "", out var st);
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"bch_{bench.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.TutoringBench,
                    From = new GridCoord(bench.X, bench.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = 9,
                    Label = $"Study Bench -> {st?.Name ?? "Desk"}"
                });
                analysis.DeskModifiers[desk.Id].MasteryMult += 0.14f;
            }
        }

        foreach (var oaDesk in overachieverDesks)
        {
            var oaStudent = studentMap[oaDesk.AssignedStudentId!];
            foreach (var shelf in bookshelves)
            {
                if (Dist(oaDesk, shelf) > 2.2f) continue;
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"circle_{oaDesk.Id}_{shelf.Id}",
                    Kind = SynergyLinkKind.StudyCircle,
                    From = new GridCoord(oaDesk.X, oaDesk.Y),
                    To = new GridCoord(shelf.X, shelf.Y),
                    Bonus = 12,
                    Label = $"{oaStudent.Name} study circle at the books"
                });
                analysis.DeskModifiers[oaDesk.Id].MasteryMult += 0.14f;
            }
        }

        foreach (var plant in plants)
        {
            foreach (var desk in strugglerDesks)
            {
                if (Dist(plant, desk) > 2.3f) continue;
                var st = studentMap[desk.AssignedStudentId!];
                analysis.SynergyLinks.Add(new SynergyLink
                {
                    Id = $"calm_{plant.Id}_{desk.Id}",
                    Kind = SynergyLinkKind.CalmHelper,
                    From = new GridCoord(plant.X, plant.Y),
                    To = new GridCoord(desk.X, desk.Y),
                    Bonus = 8,
                    Label = $"Plant calms {st.Name}"
                });
                analysis.DeskModifiers[desk.Id].CalmRate += 1.4f;
                analysis.DeskModifiers[desk.Id].MasteryMult += 0.08f;
            }
        }

        var chatterDesks = desks.Where(d =>
            d.AssignedStudentId != null &&
            studentMap.TryGetValue(d.AssignedStudentId, out var st) &&
            st.Trait == StudentTrait.Chatterbox).ToList();

        for (var i = 0; i < chatterDesks.Count; i++)
        {
            for (var j = i + 1; j < chatterDesks.Count; j++)
            {
                var a = chatterDesks[i];
                var b = chatterDesks[j];
                if (Dist(a, b) > 2.25f) continue;
                var stA = studentMap[a.AssignedStudentId!];
                var stB = studentMap[b.AssignedStudentId!];
                var blocker = FindBlockingDivider(new GridCoord(a.X, a.Y), new GridCoord(b.X, b.Y), dividers);
                if (blocker != null)
                {
                    analysis.BlockedDistractions.Add(new BlockedDistraction
                    {
                        Id = $"blk_{a.Id}_{b.Id}",
                        From = new GridCoord(a.X, a.Y),
                        To = new GridCoord(b.X, b.Y),
                        DividerPos = new GridCoord(blocker.X, blocker.Y),
                        Label = $"Divider blocks {stA.Name} & {stB.Name} chatter"
                    });
                }
                else
                {
                    var penalty = (int)MathF.Round(16 * forecast.ChatterRateMult);
                    analysis.DistractionLinks.Add(new DistractionLink
                    {
                        Id = $"chat_{a.Id}_{b.Id}",
                        Kind = DistractionLinkKind.ChatterboxPair,
                        From = new GridCoord(a.X, a.Y),
                        To = new GridCoord(b.X, b.Y),
                        Penalty = penalty,
                        Label = $"{stA.Name} & {stB.Name} chatting!"
                    });
                    analysis.DeskModifiers[a.Id].DistractionRate += 1.8f * forecast.ChatterRateMult;
                    analysis.DeskModifiers[b.Id].DistractionRate += 1.8f * forecast.ChatterRateMult;
                }
            }
        }

        var clownDesks = desks.Where(d =>
            d.AssignedStudentId != null &&
            studentMap.TryGetValue(d.AssignedStudentId, out var st) &&
            st.Trait == StudentTrait.ClassClown).ToList();
        var sleepyDesks = desks.Where(d =>
            d.AssignedStudentId != null &&
            studentMap.TryGetValue(d.AssignedStudentId, out var st) &&
            st.Trait == StudentTrait.Sleepyhead).ToList();

        foreach (var clownDesk in clownDesks)
        {
            var clown = studentMap[clownDesk.AssignedStudentId!];
            foreach (var chatDesk in chatterDesks)
            {
                if (Dist(clownDesk, chatDesk) > 2.35f) continue;
                var chatter = studentMap[chatDesk.AssignedStudentId!];
                var blocker = FindBlockingDivider(new GridCoord(clownDesk.X, clownDesk.Y), new GridCoord(chatDesk.X, chatDesk.Y), dividers);
                if (blocker != null)
                {
                    analysis.BlockedDistractions.Add(new BlockedDistraction
                    {
                        Id = $"blk_cc_{clownDesk.Id}_{chatDesk.Id}",
                        From = new GridCoord(clownDesk.X, clownDesk.Y),
                        To = new GridCoord(chatDesk.X, chatDesk.Y),
                        DividerPos = new GridCoord(blocker.X, blocker.Y),
                        Label = $"Divider splits {clown.Name} & {chatter.Name}"
                    });
                }
                else
                {
                    analysis.DistractionLinks.Add(new DistractionLink
                    {
                        Id = $"cc_{clownDesk.Id}_{chatDesk.Id}",
                        Kind = DistractionLinkKind.ClownChatter,
                        From = new GridCoord(clownDesk.X, clownDesk.Y),
                        To = new GridCoord(chatDesk.X, chatDesk.Y),
                        Penalty = 11,
                        Label = $"{clown.Name} & {chatter.Name} feeding off each other!"
                    });
                    analysis.DeskModifiers[clownDesk.Id].DistractionRate += 1.1f;
                    analysis.DeskModifiers[chatDesk.Id].DistractionRate += 1.1f;
                }
            }
        }

        foreach (var sleepyDesk in sleepyDesks)
        {
            var sleeper = studentMap[sleepyDesk.AssignedStudentId!];
            foreach (var clownDesk in clownDesks)
            {
                if (Dist(sleepyDesk, clownDesk) > 2.2f) continue;
                var clown = studentMap[clownDesk.AssignedStudentId!];
                analysis.DistractionLinks.Add(new DistractionLink
                {
                    Id = $"nap_{sleepyDesk.Id}_{clownDesk.Id}",
                    Kind = DistractionLinkKind.SleepyPair,
                    From = new GridCoord(sleepyDesk.X, sleepyDesk.Y),
                    To = new GridCoord(clownDesk.X, clownDesk.Y),
                    Penalty = 9,
                    Label = $"{clown.Name} keeps {sleeper.Name} restless"
                });
                analysis.DeskModifiers[sleepyDesk.Id].DistractionRate += 0.7f;
                analysis.DeskModifiers[clownDesk.Id].DistractionRate += 0.5f;
            }
        }

        for (var i = 0; i < sleepyDesks.Count; i++)
        {
            for (var j = i + 1; j < sleepyDesks.Count; j++)
            {
                var a = sleepyDesks[i];
                var b = sleepyDesks[j];
                if (Dist(a, b) > 2.15f) continue;
                var stA = studentMap[a.AssignedStudentId!];
                var stB = studentMap[b.AssignedStudentId!];
                analysis.DistractionLinks.Add(new DistractionLink
                {
                    Id = $"nap2_{a.Id}_{b.Id}",
                    Kind = DistractionLinkKind.SleepyPair,
                    From = new GridCoord(a.X, a.Y),
                    To = new GridCoord(b.X, b.Y),
                    Penalty = 9,
                    Label = $"{stA.Name} & {stB.Name} nap cluster"
                });
                analysis.DeskModifiers[a.Id].DistractionRate += 0.7f;
                analysis.DeskModifiers[b.Id].DistractionRate += 0.7f;
            }
        }

        var door = Constants.Doorways[side];
        var doorCoord = new GridCoord(
            side == RoomSide.Left ? Constants.RoomCols : -1,
            (door.LocalYMin + door.LocalYMax) / 2);
        // TS used ROOM_COLS - 0.5 / -0.5. GridCoord is int; keep nearby integer stand-in for divider tests.
        var doorCoordF = side == RoomSide.Left
            ? (X: Constants.RoomCols - 0.5f, Y: (door.LocalYMin + door.LocalYMax) / 2f)
            : (X: -0.5f, Y: (door.LocalYMin + door.LocalYMax) / 2f);

        foreach (var desk in desks)
        {
            if (desk.AssignedStudentId == null || !studentMap.TryGetValue(desk.AssignedStudentId, out var st) || st.Trait != StudentTrait.ClassClown)
            {
                continue;
            }

            var nearDoor =
                (side == RoomSide.Left ? desk.X >= Constants.RoomCols - 2 : desk.X <= 1) &&
                desk.Y >= door.LocalYMin - 1 &&
                desk.Y <= door.LocalYMax + 1;

            if (nearDoor)
            {
                var blocker = FindBlockingDividerFloat(desk.X, desk.Y, doorCoordF.X, doorCoordF.Y, dividers);
                if (blocker != null)
                {
                    analysis.BlockedDistractions.Add(new BlockedDistraction
                    {
                        Id = $"blk_door_{desk.Id}",
                        From = new GridCoord(desk.X, desk.Y),
                        To = doorCoord,
                        DividerPos = new GridCoord(blocker.X, blocker.Y),
                        Label = $"Divider shields {st.Name} from hallway"
                    });
                }
                else
                {
                    analysis.DistractionLinks.Add(new DistractionLink
                    {
                        Id = $"clown_door_{desk.Id}",
                        Kind = DistractionLinkKind.ClownDoor,
                        From = new GridCoord(desk.X, desk.Y),
                        To = doorCoord,
                        Penalty = 14,
                        Label = $"{st.Name} distracted by hallway door!"
                    });
                    analysis.DeskModifiers[desk.Id].DistractionRate += 1.6f;
                }
            }

            var nearWindow = desk.Y <= 1 && Constants.WindowLocalXs.Contains(desk.X);
            if (nearWindow)
            {
                var blocker = FindBlockingDividerFloat(desk.X, desk.Y, desk.X, -0.5f, dividers);
                if (blocker != null)
                {
                    analysis.BlockedDistractions.Add(new BlockedDistraction
                    {
                        Id = $"blk_win_{desk.Id}",
                        From = new GridCoord(desk.X, desk.Y),
                        To = new GridCoord(desk.X, -1),
                        DividerPos = new GridCoord(blocker.X, blocker.Y),
                        Label = $"Divider shields {st.Name} from window"
                    });
                }
                else
                {
                    analysis.DistractionLinks.Add(new DistractionLink
                    {
                        Id = $"clown_win_{desk.Id}",
                        Kind = DistractionLinkKind.ClownWindow,
                        From = new GridCoord(desk.X, desk.Y),
                        To = new GridCoord(desk.X, -1),
                        Penalty = 12,
                        Label = $"{st.Name} daydreaming at window!"
                    });
                    analysis.DeskModifiers[desk.Id].DistractionRate += 1.4f;
                }
            }
        }

        foreach (var link in analysis.SynergyLinks)
        {
            analysis.SynergyScore += link.Bonus;
            analysis.Breakdown.Add(new LayoutBreakdownEntry { Kind = "synergy", Label = link.Label, Value = link.Bonus });
        }
        foreach (var link in analysis.DistractionLinks)
        {
            analysis.DistractionScore += link.Penalty;
            analysis.Breakdown.Add(new LayoutBreakdownEntry { Kind = "distraction", Label = link.Label, Value = -link.Penalty });
        }
        foreach (var blk in analysis.BlockedDistractions)
        {
            analysis.Breakdown.Add(new LayoutBreakdownEntry { Kind = "blocked", Label = blk.Label, Value = 0 });
        }
        analysis.NetScore = analysis.SynergyScore - analysis.DistractionScore;
        return analysis;
    }

    public static bool IsTileOccupied(IReadOnlyList<FurnitureItem> furniture, int x, int y, string? ignoreId = null) =>
        furniture.Any(f => f.Id != ignoreId && f.X == x && f.Y == y);

    public static bool IsDoorwayClearTile(RoomSide side, int x, int y)
    {
        var doorX = side == RoomSide.Left ? Constants.RoomCols - 1 : 0;
        var door = Constants.Doorways[side];
        return x == doorX && y >= door.LocalYMin && y <= door.LocalYMax;
    }

    public static List<FurnitureItem> MoveFurnitureItem(RoomSide side, IReadOnlyList<FurnitureItem> furniture, string itemId, int targetX, int targetY)
    {
        if (!InRoomBounds(targetX, targetY) || IsDoorwayClearTile(side, targetX, targetY) || IsTileOccupied(furniture, targetX, targetY, itemId))
        {
            return furniture.Select(f => f.Clone()).ToList();
        }
        return furniture.Select(item =>
        {
            var clone = item.Clone();
            if (clone.Id == itemId)
            {
                clone.X = targetX;
                clone.Y = targetY;
            }
            return clone;
        }).ToList();
    }

    public static List<FurnitureItem> RotateFurnitureItem(IReadOnlyList<FurnitureItem> furniture, string itemId) =>
        furniture.Select(item =>
        {
            var clone = item.Clone();
            if (clone.Id == itemId)
            {
                clone.Facing = Constants.RotateDirection(clone.Facing);
            }
            return clone;
        }).ToList();

    public static (List<FurnitureItem> Furniture, List<FurnitureType> Inventory, string? PlacedId) PlaceFurnitureFromInventory(
        RoomSide side,
        IReadOnlyList<FurnitureItem> furniture,
        IReadOnlyList<FurnitureType> inventory,
        int inventoryIndex,
        int targetX,
        int targetY,
        Direction facing = Direction.S)
    {
        var nextFurniture = furniture.Select(f => f.Clone()).ToList();
        var nextInventory = inventory.ToList();
        if (inventoryIndex < 0 || inventoryIndex >= inventory.Count)
        {
            return (nextFurniture, nextInventory, null);
        }
        if (!InRoomBounds(targetX, targetY) || IsDoorwayClearTile(side, targetX, targetY) || IsTileOccupied(furniture, targetX, targetY))
        {
            return (nextFurniture, nextInventory, null);
        }
        var type = inventory[inventoryIndex];
        var newId = $"{(side == RoomSide.Left ? "L" : "R")}_{type}_{Guid.NewGuid().ToString("N")[..8]}";
        nextFurniture.Add(new FurnitureItem { Id = newId, Type = type, X = targetX, Y = targetY, Facing = facing });
        nextInventory.RemoveAt(inventoryIndex);
        return (nextFurniture, nextInventory, newId);
    }

    public static List<FurnitureItem> AssignOrSwapStudentSeat(IReadOnlyList<FurnitureItem> furniture, string deskId, string studentId)
    {
        var targetDesk = furniture.FirstOrDefault(f => f.Id == deskId && f.Type == FurnitureType.Desk);
        if (targetDesk == null)
        {
            return furniture.Select(f => f.Clone()).ToList();
        }
        var previousStudentAtTarget = targetDesk.AssignedStudentId;
        var previousDeskOfStudent = furniture.FirstOrDefault(f => f.Type == FurnitureType.Desk && f.AssignedStudentId == studentId);
        return furniture.Select(item =>
        {
            var clone = item.Clone();
            if (clone.Id == deskId)
            {
                clone.AssignedStudentId = studentId;
            }
            else if (previousDeskOfStudent != null && clone.Id == previousDeskOfStudent.Id)
            {
                clone.AssignedStudentId = previousStudentAtTarget;
            }
            return clone;
        }).ToList();
    }

    public static List<FurnitureItem> AutoSeatStudentsInRoom(IReadOnlyList<FurnitureItem> furniture, IReadOnlyList<StudentState> studentsInRoom)
    {
        var validIds = studentsInRoom.Select(s => s.Id).ToHashSet();
        var assigned = new HashSet<string>();
        var cleaned = furniture.Select(item =>
        {
            var clone = item.Clone();
            if (clone.Type != FurnitureType.Desk) return clone;
            if (clone.AssignedStudentId != null && validIds.Contains(clone.AssignedStudentId) && assigned.Add(clone.AssignedStudentId))
            {
                return clone;
            }
            clone.AssignedStudentId = null;
            return clone;
        }).ToList();

        var unassigned = studentsInRoom.Where(s => !assigned.Contains(s.Id)).ToList();
        var idx = 0;
        foreach (var item in cleaned)
        {
            if (item.Type == FurnitureType.Desk && item.AssignedStudentId == null && idx < unassigned.Count)
            {
                item.AssignedStudentId = unassigned[idx++].Id;
            }
        }
        return cleaned;
    }

    private static bool InRoomBounds(int x, int y) => x >= 0 && x < Constants.RoomCols && y >= 0 && y < Constants.RoomRows;

    private static float Dist(GridCoord a, GridCoord b) => DistF(a.X, a.Y, b.X, b.Y);
    private static float Dist(FurnitureItem a, FurnitureItem b) => DistF(a.X, a.Y, b.X, b.Y);
    private static float Dist(FurnitureItem a, GridCoord b) => DistF(a.X, a.Y, b.X, b.Y);
    private static float DistF(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    private static bool PointNearSegment(GridCoord p, GridCoord a, GridCoord b) =>
        PointNearSegmentF(p.X, p.Y, a.X, a.Y, b.X, b.Y);

    private static FurnitureItem? FindBlockingDividerFloat(float ax, float ay, float bx, float by, IReadOnlyList<FurnitureItem> dividers)
    {
        var pairDist = DistF(ax, ay, bx, by);
        foreach (var div in dividers)
        {
            if (PointNearSegmentF(div.X, div.Y, ax, ay, bx, by))
            {
                return div;
            }
            if (pairDist <= 1.5f && DistF(div.X, div.Y, ax, ay) <= 1.45f && DistF(div.X, div.Y, bx, by) <= 1.45f)
            {
                return div;
            }
        }
        return null;
    }

    private static bool PointNearSegmentF(float px, float py, float ax, float ay, float bx, float by)
    {
        var abx = bx - ax;
        var aby = by - ay;
        var lenSq = abx * abx + aby * aby;
        if (lenSq < 0.001f) return false;
        var t = ((px - ax) * abx + (py - ay) * aby) / lenSq;
        if (t < 0.05f || t > 0.95f) return false;
        var projX = ax + t * abx;
        var projY = ay + t * aby;
        return DistF(px, py, projX, projY) <= 0.72f;
    }
}
