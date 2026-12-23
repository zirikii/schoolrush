namespace SchoolRush.Core;

public static class AiRival
{
    public static void OptimizeAIRivalLayout(GameState state, RoomSide side = RoomSide.Right)
    {
        var room = state.Classrooms[side];
        var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();

        while (room.Inventory.Count > 0)
        {
            var bestScore = float.NegativeInfinity;
            (int X, int Y)? bestPos = null;
            for (var y = 1; y < Constants.RoomRows - 1; y++)
            {
                for (var x = 1; x < Constants.RoomCols - 1; x++)
                {
                    if (LayoutEngine.IsDoorwayClearTile(side, x, y) || LayoutEngine.IsTileOccupied(room.Furniture, x, y))
                    {
                        continue;
                    }
                    var trial = LayoutEngine.PlaceFurnitureFromInventory(side, room.Furniture, room.Inventory, 0, x, y, Direction.S);
                    if (trial.PlacedId == null) continue;
                    var analysis = LayoutEngine.AnalyzeClassroomLayout(side, trial.Furniture, roomStudents, state.Forecast);
                    if (analysis.NetScore > bestScore)
                    {
                        bestScore = analysis.NetScore;
                        bestPos = (x, y);
                    }
                }
            }
            if (bestPos == null) break;
            var placed = LayoutEngine.PlaceFurnitureFromInventory(side, room.Furniture, room.Inventory, 0, bestPos.Value.X, bestPos.Value.Y, Direction.S);
            room.Furniture = placed.Furniture;
            room.Inventory = placed.Inventory;
        }

        var currentScore = LayoutEngine.AnalyzeClassroomLayout(side, room.Furniture, roomStudents, state.Forecast).NetScore;
        foreach (var item in room.Furniture.ToList())
        {
            if (item.Type is not (FurnitureType.Whiteboard or FurnitureType.Fan)) continue;
            var bestFurniture = room.Furniture;
            var trialFurniture = room.Furniture;
            for (var r = 0; r < 4; r++)
            {
                trialFurniture = LayoutEngine.RotateFurnitureItem(trialFurniture, item.Id);
                var score = LayoutEngine.AnalyzeClassroomLayout(side, trialFurniture, roomStudents, state.Forecast).NetScore;
                if (score > currentScore)
                {
                    currentScore = score;
                    bestFurniture = trialFurniture;
                }
            }
            room.Furniture = bestFurniture;
        }

        var analysisNow = LayoutEngine.AnalyzeClassroomLayout(side, room.Furniture, roomStudents, state.Forecast);
        if (analysisNow.DistractionLinks.Count > 0)
        {
            var firstDist = analysisNow.DistractionLinks[0];
            var offendingDesk = room.Furniture.FirstOrDefault(f => f.Type == FurnitureType.Desk && f.X == firstDist.From.X && f.Y == firstDist.From.Y);
            if (offendingDesk != null)
            {
                var bestFurniture = room.Furniture;
                for (var y = 2; y <= 6; y++)
                {
                    for (var x = 2; x <= 6; x++)
                    {
                        if (LayoutEngine.IsDoorwayClearTile(side, x, y) || LayoutEngine.IsTileOccupied(room.Furniture, x, y, offendingDesk.Id))
                        {
                            continue;
                        }
                        var candidate = room.Furniture.Select(f =>
                        {
                            var clone = f.Clone();
                            if (clone.Id == offendingDesk.Id)
                            {
                                clone.X = x;
                                clone.Y = y;
                            }
                            return clone;
                        }).ToList();
                        var score = LayoutEngine.AnalyzeClassroomLayout(side, candidate, roomStudents, state.Forecast).NetScore;
                        if (score > currentScore + 3)
                        {
                            currentScore = score;
                            bestFurniture = candidate;
                        }
                    }
                }
                room.Furniture = bestFurniture;
            }
        }
    }

    public static List<SimSoundEvent> StepAIRivalTeacher(GameState state, float dt, RoomSide side = RoomSide.Right, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        var events = new List<SimSoundEvent>();
        var teacher = state.Teachers[side];
        if (!teacher.IsAI || state.Phase != GamePhase.Period) return events;

        var roomStudents = state.Students.Where(s => s.RoomSide == side && s.Seated).ToList();
        float? targetX = null;
        float? targetY = null;
        var urgency = 0f;

        var roomPlanes = state.Airplanes.Where(p => p.RoomSide == side).ToList();
        if (roomPlanes.Count > 0)
        {
            targetX = roomPlanes[0].X;
            targetY = roomPlanes[0].Y;
            urgency = 5;
        }

        if (urgency < 4)
        {
            var bestPriority = 0f;
            foreach (var stu in roomStudents)
            {
                var prio = 0f;
                if (stu.Emote == StudentEmote.HandRaised) prio = 4 + stu.HandRaisedTimer * 0.2f;
                else if (stu.Emote == StudentEmote.Sleeping) prio = 3.5f;
                else if (stu.Emote is StudentEmote.Chatting or StudentEmote.Clown) prio = 3.0f;
                if (prio > bestPriority)
                {
                    bestPriority = prio;
                    targetX = stu.WorldX;
                    targetY = stu.WorldY;
                    urgency = prio;
                }
            }
        }

        if (targetX == null || targetY == null)
        {
            var board = state.Classrooms[side].Furniture.FirstOrDefault(f => f.Type == FurnitureType.Whiteboard);
            if (board != null)
            {
                var bw = Constants.LocalToWorld(side, board.X, board.Y);
                targetX = bw.X + 0.5f;
                targetY = bw.Y + 1.05f;
                urgency = 1;
            }
        }

        var input = InputState.Empty();
        if (targetX != null && targetY != null)
        {
            var dx = targetX.Value - teacher.WorldX;
            var dy = targetY.Value - teacher.WorldY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > 0.45f)
            {
                if (dx < -0.18f) input.Left = true;
                if (dx > 0.18f) input.Right = true;
                if (dy < -0.18f) input.Up = true;
                if (dy > 0.18f) input.Down = true;
                if (urgency >= 3.5f && dist > 2.6f && teacher.DashCooldown <= 0) input.DashPressed = true;
            }
            if (dist <= 1.75f && teacher.InteractAnimTimer <= 0 && teacher.ChannelingBoardTimer <= 0)
            {
                if (urgency >= 3 || (urgency == 1 && roomStudents.Count > 0 && rng() < dt * 1.4))
                {
                    Simulation.PerformTeacherInteract(state, side, events);
                }
            }
        }

        if (teacher.PopQuizCooldown <= 0 && roomStudents.Count >= 4 &&
            state.TimeRemaining < state.PeriodDuration * 0.65f && state.TimeRemaining > 8)
        {
            var avgEnergy = roomStudents.Average(s => s.Energy);
            if (avgEnergy > 58 && rng() < dt * 0.045)
            {
                Simulation.TriggerPopQuiz(state, side, events);
            }
        }

        Simulation.StepTeacherMovement(state, side, input, dt, events, rng);
        return events;
    }

    public static UpgradeCard ChooseAIRivalUpgrade(IReadOnlyList<UpgradeCard> options) =>
        options.FirstOrDefault(c => c.Category == UpgradeCategory.Gadget) ?? options[0];
}
