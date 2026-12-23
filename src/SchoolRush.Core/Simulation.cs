namespace SchoolRush.Core;

public static class Simulation
{
    private static int _uid;

    public static DailyForecast PickForecastForPeriod(int term, int period)
    {
        var idx = ((term - 1) * Constants.PeriodsPerTerm + (period - 1)) % Constants.DailyForecasts.Length;
        return Constants.DailyForecasts[idx];
    }

    public static (float MinX, float MaxX, float MinY, float MaxY) GetRoomBoundsWorld(RoomSide side)
    {
        var origin = Constants.RoomOrigins[side];
        return (origin.X + 0.42f, origin.X + Constants.RoomCols - 0.42f, origin.Y + 0.45f, origin.Y + Constants.RoomRows - 0.42f);
    }

    public static void ResetPositionsForPeriodStart(GameState state, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var origin = Constants.RoomOrigins[side];
            var teacher = state.Teachers[side];
            teacher.WorldX = origin.X + Constants.RoomCols / 2f;
            teacher.WorldY = origin.Y + 2.7f;
            teacher.Facing = Direction.S;
            teacher.DashCooldown = 0;
            teacher.DashActiveTimer = 0;
            teacher.PopQuizCooldown = 0;
            teacher.PopQuizFlashTimer = 0;
            teacher.ChannelingBoardTimer = 0;
            teacher.InteractAnimTimer = 0;
            teacher.Ready = false;

            var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, roomStudents);
        }

        PlaceInHallway(state, RoomSide.Left);
        PlaceInHallway(state, RoomSide.Right);

        state.Airplanes.Clear();
        state.Effects.Clear();
        state.DustPuffs.Clear();
        state.TimeRemaining = state.PeriodDuration;
        state.Phase = GamePhase.Period;
    }

    public static bool TriggerPopQuiz(GameState state, RoomSide side, List<SimSoundEvent> events)
    {
        var teacher = state.Teachers[side];
        if (teacher.PopQuizCooldown > 0) return false;

        teacher.PopQuizCooldown = 15;
        teacher.PopQuizFlashTimer = 1.15f;
        teacher.PopQuizzesUsed += 1;

        var stressFactor = Math.Max(0.55f, 1 - state.CampusUpgrades.CourtyardLevel * 0.15f);
        foreach (var stu in state.Students.Where(s => s.RoomSide == side))
        {
            stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + 14, 0, 100);
            stu.Energy = Clamp(stu.Energy - 18, 5, 100);
            stu.Stress = Clamp(stu.Stress + MathF.Round(20 * stressFactor), 0, 100);
            stu.Emote = StudentEmote.Stressed;
            stu.EmoteTimer = 2.0f;
            AddFloatingEffect(state, stu.WorldX, stu.WorldY - 0.6f, "+14 Quiz!", "#e8a838", 1.4f);
        }

        state.ToastMessage = $"{teacher.Name} dropped a Pop Quiz! (+14 Mastery, -Energy, +Stress)";
        state.ToastTimer = 3.2f;
        events.Add(SimSoundEvent.PopQuiz);
        return true;
    }

    public static bool PerformTeacherInteract(GameState state, RoomSide side, List<SimSoundEvent> events, (float X, float Y)? clickWorld = null)
    {
        var teacher = state.Teachers[side];
        var refX = clickWorld?.X ?? teacher.WorldX;
        var refY = clickWorld?.Y ?? teacher.WorldY;
        teacher.InteractAnimTimer = 0.28f;

        var planeIdx = state.Airplanes.FindIndex(p =>
            p.RoomSide == side &&
            (Hypot(p.X - teacher.WorldX, p.Y - teacher.WorldY) <= 2.3f ||
             (clickWorld != null && Hypot(p.X - clickWorld.Value.X, p.Y - clickWorld.Value.Y) <= 1.6f)));
        if (planeIdx >= 0)
        {
            var plane = state.Airplanes[planeIdx];
            state.Airplanes.RemoveAt(planeIdx);
            teacher.DisruptionsStopped += 1;
            foreach (var s in state.Students.Where(s => s.RoomSide == side))
            {
                s.MasteryBySide[side] = Clamp(s.MasteryBySide[side] + 2.5f, 0, 100);
                s.Stress = Clamp(s.Stress - 4, 0, 100);
            }
            AddFloatingEffect(state, plane.X, plane.Y - 0.4f, "Confiscated!", "#4fa870", 1.3f);
            events.Add(SimSoundEvent.AirplaneCaught);
            return true;
        }

        var roomStudents = state.Students.Where(s => s.RoomSide == side && s.Seated).ToList();
        StudentState? bestUrgent = null;
        var bestUrgentDist = float.PositiveInfinity;
        foreach (var stu in roomStudents)
        {
            var isUrgent = stu.Emote is StudentEmote.HandRaised or StudentEmote.Sleeping or StudentEmote.Chatting or StudentEmote.Clown;
            if (!isUrgent) continue;
            var dTeacher = Hypot(stu.WorldX - teacher.WorldX, stu.WorldY - teacher.WorldY);
            var dRef = Hypot(stu.WorldX - refX, stu.WorldY - refY);
            var withinRange = dTeacher <= 2.4f || (clickWorld != null && dRef <= 1.4f && dTeacher <= 4.5f);
            if (withinRange && dRef < bestUrgentDist)
            {
                bestUrgent = stu;
                bestUrgentDist = dRef;
            }
        }

        if (bestUrgent != null)
        {
            if (bestUrgent.Emote == StudentEmote.HandRaised)
            {
                bestUrgent.MasteryBySide[side] = Clamp(bestUrgent.MasteryBySide[side] + 12, 0, 100);
                bestUrgent.Focus = Clamp(bestUrgent.Focus + 10, 0, 100);
                bestUrgent.Stress = Clamp(bestUrgent.Stress - 6, 0, 100);
                bestUrgent.Emote = StudentEmote.Mastery;
                bestUrgent.EmoteTimer = 1.4f;
                bestUrgent.HandRaisedTimer = 0;
                teacher.HandsAnswered += 1;
                AddFloatingEffect(state, bestUrgent.WorldX, bestUrgent.WorldY - 0.65f, "+12 Mastery", "#f4c542", 1.4f);
                events.Add(SimSoundEvent.HandAnswered);
                return true;
            }
            if (bestUrgent.Emote == StudentEmote.Sleeping)
            {
                bestUrgent.Energy = Clamp(bestUrgent.Energy + 24, 0, 100);
                bestUrgent.Focus = Clamp(bestUrgent.Focus + 12, 0, 100);
                bestUrgent.Emote = StudentEmote.Calm;
                bestUrgent.EmoteTimer = 1.2f;
                bestUrgent.SleepTimer = 0;
                teacher.SleepersWoken += 1;
                AddFloatingEffect(state, bestUrgent.WorldX, bestUrgent.WorldY - 0.65f, "Wide Awake!", "#6ea8dc", 1.3f);
                events.Add(SimSoundEvent.WakeUp);
                return true;
            }
            if (bestUrgent.Emote is StudentEmote.Chatting or StudentEmote.Clown)
            {
                bestUrgent.Stress = Clamp(bestUrgent.Stress - 15, 0, 100);
                bestUrgent.Focus = Clamp(bestUrgent.Focus + 16, 0, 100);
                bestUrgent.MasteryBySide[side] = Clamp(bestUrgent.MasteryBySide[side] + 5, 0, 100);
                bestUrgent.Emote = StudentEmote.Calm;
                bestUrgent.EmoteTimer = 1.2f;
                bestUrgent.ChatterTimer = 0;
                teacher.DisruptionsStopped += 1;
                AddFloatingEffect(state, bestUrgent.WorldX, bestUrgent.WorldY - 0.65f, "Shh! Focused", "#5ea66f", 1.3f);
                events.Add(SimSoundEvent.QuietChatter);
                return true;
            }
        }

        foreach (var board in state.Classrooms[side].Furniture.Where(f => f.Type == FurnitureType.Whiteboard))
        {
            var bw = Constants.LocalToWorld(side, board.X, board.Y);
            var bx = bw.X + 0.5f;
            var by = bw.Y + 0.5f;
            var dTeacher = Hypot(bx - teacher.WorldX, by - teacher.WorldY);
            var dRef = Hypot(bx - refX, by - refY);
            if (dTeacher <= 2.35f || (clickWorld != null && dRef <= 1.3f && dTeacher <= 3.8f))
            {
                teacher.ChannelingBoardTimer = 1.2f;
                var cone = LayoutEngine.GetWhiteboardConeTiles(board);
                var desks = state.Classrooms[side].Furniture.Where(f => f.Type == FurnitureType.Desk);
                var bonus = (int)MathF.Round(5.5f * state.Forecast.BoardBonusMult);
                var boostedCount = 0;
                foreach (var desk in desks)
                {
                    if (desk.AssignedStudentId == null) continue;
                    if (!cone.Any(t => t.X == desk.X && t.Y == desk.Y)) continue;
                    var stu = roomStudents.FirstOrDefault(s => s.Id == desk.AssignedStudentId);
                    if (stu == null || stu.Emote == StudentEmote.Sleeping) continue;
                    stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + bonus, 0, 100);
                    stu.Emote = StudentEmote.Mastery;
                    stu.EmoteTimer = 1.0f;
                    boostedCount += 1;
                    AddFloatingEffect(state, stu.WorldX, stu.WorldY - 0.55f, $"+{bonus} Board", "#52a878", 1.1f);
                }
                if (boostedCount == 0)
                {
                    AddFloatingEffect(state, bx, by - 0.5f, "Board Lecture!", "#52a878", 1.1f);
                }
                events.Add(SimSoundEvent.Whiteboard);
                return true;
            }
        }

        StudentState? nearestStudent = null;
        var nearestDist = 2.0f;
        foreach (var stu in roomStudents)
        {
            var d = Hypot(stu.WorldX - teacher.WorldX, stu.WorldY - teacher.WorldY);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearestStudent = stu;
            }
        }
        if (nearestStudent != null)
        {
            nearestStudent.MasteryBySide[side] = Clamp(nearestStudent.MasteryBySide[side] + 3.5f, 0, 100);
            nearestStudent.Stress = Clamp(nearestStudent.Stress - 5, 0, 100);
            nearestStudent.Emote = StudentEmote.Calm;
            nearestStudent.EmoteTimer = 1.0f;
            AddFloatingEffect(state, nearestStudent.WorldX, nearestStudent.WorldY - 0.6f, "+3.5 Encouraged", "#76b583", 1.1f);
            events.Add(SimSoundEvent.HandAnswered);
            return true;
        }

        return false;
    }

    public static void StepTeacherMovement(GameState state, RoomSide side, InputState input, float dt, List<SimSoundEvent> events, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        var teacher = state.Teachers[side];
        var espressos = state.Classrooms[side].Furniture.Where(f => f.Type == FurnitureType.Espresso);
        var nearEspresso = espressos.Any(e =>
        {
            var w = Constants.LocalToWorld(side, e.X, e.Y);
            return Hypot(w.X + 0.5f - teacher.WorldX, w.Y + 0.5f - teacher.WorldY) <= 2.3f;
        });

        if (teacher.DashCooldown > 0) teacher.DashCooldown = Math.Max(0, teacher.DashCooldown - dt * (nearEspresso ? 1.45f : 1f));
        if (teacher.DashActiveTimer > 0) teacher.DashActiveTimer = Math.Max(0, teacher.DashActiveTimer - dt);
        if (teacher.PopQuizCooldown > 0) teacher.PopQuizCooldown = Math.Max(0, teacher.PopQuizCooldown - dt);
        if (teacher.PopQuizFlashTimer > 0) teacher.PopQuizFlashTimer = Math.Max(0, teacher.PopQuizFlashTimer - dt);
        if (teacher.ChannelingBoardTimer > 0) teacher.ChannelingBoardTimer = Math.Max(0, teacher.ChannelingBoardTimer - dt);
        if (teacher.InteractAnimTimer > 0) teacher.InteractAnimTimer = Math.Max(0, teacher.InteractAnimTimer - dt);

        float mx = 0, my = 0;
        if (input.Left) mx -= 1;
        if (input.Right) mx += 1;
        if (input.Up) my -= 1;
        if (input.Down) my += 1;

        if (input.DashPressed && teacher.DashCooldown <= 0)
        {
            teacher.DashCooldown = 2.6f;
            teacher.DashActiveTimer = 0.24f;
            events.Add(SimSoundEvent.Dash);
            state.DustPuffs.Add(new DustPuff { Id = Uid("dust"), WorldX = teacher.WorldX, WorldY = teacher.WorldY + 0.25f, Duration = 0.45f });
        }

        if (mx != 0 || my != 0)
        {
            var len = MathF.Sqrt(mx * mx + my * my);
            mx /= len;
            my /= len;
            var baseSpeed = 4.35f * (1 + teacher.SpeedBonus);
            var speed = teacher.DashActiveTimer > 0 ? baseSpeed * 2.35f : baseSpeed;
            teacher.WorldX += mx * speed * dt;
            teacher.WorldY += my * speed * dt;
            teacher.WalkPhase += dt * (teacher.DashActiveTimer > 0 ? 18 : 10);
            teacher.Facing = Math.Abs(mx) >= Math.Abs(my) ? (mx > 0 ? Direction.E : Direction.W) : (my > 0 ? Direction.S : Direction.N);
            if (teacher.DashActiveTimer > 0 && rng() < dt * 28)
            {
                state.DustPuffs.Add(new DustPuff { Id = Uid("dust"), WorldX = teacher.WorldX, WorldY = teacher.WorldY + 0.25f, Duration = 0.4f });
            }
        }

        var bounds = GetRoomBoundsWorld(side);
        teacher.WorldX = Clamp(teacher.WorldX, bounds.MinX, bounds.MaxX);
        teacher.WorldY = Clamp(teacher.WorldY, bounds.MinY, bounds.MaxY);

        if (input.InteractPressed) PerformTeacherInteract(state, side, events);
        if (input.PopQuizPressed) TriggerPopQuiz(state, side, events);
    }

    public static List<SimSoundEvent> StepPeriodSimulation(GameState state, float dt, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        var events = new List<SimSoundEvent>();
        if (state.Phase != GamePhase.Period) return events;

        state.Elapsed += dt;
        state.TimeRemaining = Math.Max(0, state.TimeRemaining - dt);
        if (state.ToastTimer > 0)
        {
            state.ToastTimer = Math.Max(0, state.ToastTimer - dt);
            if (state.ToastTimer == 0) state.ToastMessage = null;
        }

        var analysisBySide = new Dictionary<RoomSide, LayoutAnalysis>
        {
            [RoomSide.Left] = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, state.Classrooms[RoomSide.Left].Furniture, state.Students.Where(s => s.RoomSide == RoomSide.Left).ToList(), state.Forecast),
            [RoomSide.Right] = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Right, state.Classrooms[RoomSide.Right].Furniture, state.Students.Where(s => s.RoomSide == RoomSide.Right).ToList(), state.Forecast)
        };

        var libraryBonus = 1 + state.CampusUpgrades.LibraryLevel * 0.12f;
        var courtyardStressMult = Math.Max(0.55f, 1 - state.CampusUpgrades.CourtyardLevel * 0.15f);
        var cafeteriaDrainMult = Math.Max(0.6f, 1 - state.CampusUpgrades.CafeteriaLevel * 0.18f);

        foreach (var stu in state.Students)
        {
            if (!stu.Seated)
            {
                var arrived = WalkStudentToRoomTarget(stu, dt);
                if (arrived)
                {
                    stu.Seated = true;
                    var desk = state.Classrooms[stu.RoomSide].Furniture.FirstOrDefault(f => f.Id == stu.DeskId);
                    if (desk != null)
                    {
                        var w = Constants.LocalToWorld(stu.RoomSide, desk.X, desk.Y);
                        stu.WorldX = w.X + 0.5f;
                        stu.WorldY = w.Y + 0.62f;
                    }
                    stu.Facing = desk?.Facing ?? Direction.N;
                }
                continue;
            }

            var side = stu.RoomSide;
            var analysis = analysisBySide[side];
            var deskSeated = state.Classrooms[side].Furniture.FirstOrDefault(f => f.Id == stu.DeskId);
            var mods = (stu.DeskId != null && analysis.DeskModifiers.TryGetValue(stu.DeskId, out var found))
                ? found
                : new DeskModifier();

            if (stu.EmoteTimer > 0)
            {
                stu.EmoteTimer = Math.Max(0, stu.EmoteTimer - dt);
                if (stu.EmoteTimer == 0 && stu.Emote is StudentEmote.Calm or StudentEmote.Mastery or StudentEmote.Stressed)
                {
                    stu.Emote = StudentEmote.None;
                }
            }

            var traitDrain = stu.Trait == StudentTrait.Sleepyhead ? 1.55f * state.Forecast.SleepRateMult : 0.65f;
            var netEnergy = (mods.EnergyRate * 0.6f - traitDrain * cafeteriaDrainMult) * dt;
            stu.Energy = Clamp(stu.Energy + netEnergy, 5, 100);

            var distractionStress = mods.DistractionRate * 1.15f * courtyardStressMult;
            var calmRelief = (0.45f + mods.CalmRate * 0.65f) * (stu.Emote == StudentEmote.Chatting ? 0.35f : 1f);
            stu.Stress = Clamp(stu.Stress + (distractionStress - calmRelief) * dt, 0, 100);

            var targetFocus = Clamp(100 - stu.Stress * 0.72f - (100 - stu.Energy) * 0.35f, 10, 100);
            stu.Focus += (targetFocus - stu.Focus) * Math.Min(1, dt * 1.8f);

            var inCrisis = stu.Emote is StudentEmote.HandRaised or StudentEmote.Sleeping or StudentEmote.Chatting or StudentEmote.Clown;
            if (!inCrisis)
            {
                if (!mods.AntiNap)
                {
                    var sleepChanceBase = stu.Trait == StudentTrait.Sleepyhead
                        ? 0.055f * state.Forecast.SleepRateMult
                        : stu.Energy < 38 ? 0.04f * state.Forecast.SleepRateMult : 0f;
                    if (sleepChanceBase > 0 && rng() < sleepChanceBase * dt)
                    {
                        stu.Emote = StudentEmote.Sleeping;
                        stu.SleepTimer = 0;
                    }
                }

                if (stu.Emote == StudentEmote.None && stu.Trait == StudentTrait.Chatterbox && mods.DistractionRate > 0)
                {
                    var chatChance = 0.065f * state.Forecast.ChatterRateMult;
                    if (rng() < chatChance * dt)
                    {
                        stu.Emote = StudentEmote.Chatting;
                        stu.ChatterTimer = 0;
                    }
                }

                if (stu.Emote == StudentEmote.None)
                {
                    var handChance = stu.Trait == StudentTrait.Struggler ? 0.12f : stu.Trait == StudentTrait.Overachiever ? 0.08f : 0.05f;
                    if (rng() < handChance * dt)
                    {
                        stu.Emote = StudentEmote.HandRaised;
                        stu.HandRaisedTimer = 0;
                    }
                }
            }

            if (stu.Trait == StudentTrait.ClassClown && stu.Emote != StudentEmote.Sleeping)
            {
                var clownRate = mods.DistractionRate > 0 ? 1.55f : 0.85f;
                stu.ClownCooldown -= dt * clownRate;
                if (stu.ClownCooldown <= 0)
                {
                    stu.ClownCooldown = 9.5f + (float)rng() * 5.5f;
                    var targets = state.Students.Where(other => other.RoomSide == side && other.Id != stu.Id && other.Seated).ToList();
                    if (targets.Count > 0)
                    {
                        var target = targets[(int)(rng() * targets.Count) % targets.Count];
                        var dx = target.WorldX - stu.WorldX;
                        var dy = target.WorldY - stu.WorldY;
                        var d = Math.Max(0.1f, Hypot(dx, dy));
                        state.Airplanes.Add(new PaperAirplane
                        {
                            Id = Uid("plane"),
                            RoomSide = side,
                            FromStudentId = stu.Id,
                            TargetStudentId = target.Id,
                            X = stu.WorldX,
                            Y = stu.WorldY - 0.3f,
                            Vx = dx / d * 2.75f,
                            Vy = dy / d * 2.75f,
                            Life = 4.5f
                        });
                        stu.Emote = StudentEmote.Clown;
                        stu.EmoteTimer = 1.6f;
                    }
                }
            }

            var baseMasteryRate = stu.Trait == StudentTrait.Overachiever ? 0.85f : stu.Trait == StudentTrait.Struggler ? 0.55f : 0.68f;
            if (stu.Emote == StudentEmote.Sleeping)
            {
                stu.SleepTimer += dt;
                if (deskSeated != null) AddHeatmapSample(state, side, deskSeated.X, deskSeated.Y, dt * 1.15f, "Dozed off");
            }
            else if (stu.Emote == StudentEmote.Chatting)
            {
                stu.ChatterTimer += dt;
                stu.Stress = Clamp(stu.Stress + 2.2f * dt * courtyardStressMult, 0, 100);
                if (deskSeated != null) AddHeatmapSample(state, side, deskSeated.X, deskSeated.Y, dt * 1.1f, "Chatterbox distraction");
            }
            else
            {
                var focusFactor = 0.45f + (stu.Focus / 100f) * 0.7f;
                var waitingPenalty = stu.Emote == StudentEmote.HandRaised ? 0.45f : 1f;
                var gain = baseMasteryRate * mods.MasteryMult * libraryBonus * focusFactor * waitingPenalty * dt;
                stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + gain, 0, 100);

                if (stu.Emote == StudentEmote.HandRaised)
                {
                    stu.HandRaisedTimer += dt;
                    if (deskSeated != null) AddHeatmapSample(state, side, deskSeated.X, deskSeated.Y, dt * 1.2f, "Waited for help");
                    if (stu.HandRaisedTimer > 12)
                    {
                        stu.Emote = StudentEmote.Stressed;
                        stu.EmoteTimer = 1.8f;
                        stu.Stress = Clamp(stu.Stress + 10 * courtyardStressMult, 0, 100);
                        stu.HandRaisedTimer = 0;
                    }
                }
                else if (stu.Stress >= 62 && deskSeated != null)
                {
                    AddHeatmapSample(state, side, deskSeated.X, deskSeated.Y, dt * 0.7f, "High stress");
                }
            }
        }

        SeparateWalkingStudents(state.Students);
        SeparateWalkingStudents(state.Students);

        for (var i = state.Airplanes.Count - 1; i >= 0; i--)
        {
            var plane = state.Airplanes[i];
            plane.X += plane.Vx * dt;
            plane.Y += plane.Vy * dt;
            plane.Life -= dt;
            var target = state.Students.FirstOrDefault(s => s.Id == plane.TargetStudentId);
            if (target != null && Hypot(plane.X - target.WorldX, plane.Y - target.WorldY) <= 0.55f)
            {
                target.Stress = Clamp(target.Stress + 11 * courtyardStressMult, 0, 100);
                target.Focus = Clamp(target.Focus - 14, 0, 100);
                target.Emote = StudentEmote.Stressed;
                target.EmoteTimer = 1.6f;
                AddFloatingEffect(state, target.WorldX, target.WorldY - 0.6f, "Bonk! +Stress", "#d9534f", 1.2f);
                var desk = state.Classrooms[plane.RoomSide].Furniture.FirstOrDefault(f => f.Id == target.DeskId);
                if (desk != null) AddHeatmapSample(state, plane.RoomSide, desk.X, desk.Y, 1.8f, "Paper airplane hit");
                state.Airplanes.RemoveAt(i);
                continue;
            }
            var bounds = GetRoomBoundsWorld(plane.RoomSide);
            if (plane.Life <= 0 || plane.X < bounds.MinX - 0.5f || plane.X > bounds.MaxX + 0.5f || plane.Y < bounds.MinY - 0.5f || plane.Y > bounds.MaxY + 0.5f)
            {
                state.Airplanes.RemoveAt(i);
            }
        }

        for (var i = state.Effects.Count - 1; i >= 0; i--)
        {
            state.Effects[i].Age += dt;
            if (state.Effects[i].Age >= state.Effects[i].Duration) state.Effects.RemoveAt(i);
        }
        for (var i = state.DustPuffs.Count - 1; i >= 0; i--)
        {
            state.DustPuffs[i].Age += dt;
            if (state.DustPuffs[i].Age >= state.DustPuffs[i].Duration) state.DustPuffs.RemoveAt(i);
        }

        if (state.TimeRemaining <= 0)
        {
            events.Add(SimSoundEvent.Bell);
            if (state.Period >= Constants.PeriodsPerTerm)
            {
                FinishTermAndBuildExamDay(state);
                events.Add(SimSoundEvent.ExamFanfare);
            }
            else
            {
                TriggerHallwayRotation(state, rng);
            }
        }

        return events;
    }

    public static void TriggerHallwayRotation(GameState state, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        var ripples = new List<RotationRippleEntry>();
        foreach (var stu in state.Students)
        {
            var previousSide = stu.RoomSide;
            var nextSide = previousSide == RoomSide.Left ? RoomSide.Right : RoomSide.Left;
            var prevTeacher = state.Teachers[previousSide];
            var status = "steady";
            var note = $"Crossed over steadily from {prevTeacher.Name}'s class.";
            if (stu.Stress >= 52 || stu.Energy <= 52)
            {
                status = "stressed";
                note = prevTeacher.PopQuizzesUsed > 0
                    ? $"Arrived drained ({MathF.Round(stu.Energy)}% Energy, {MathF.Round(stu.Stress)}% Stress) after {prevTeacher.Name}'s Pop Quiz!"
                    : $"Arrived worn out ({MathF.Round(stu.Energy)}% Energy, {MathF.Round(stu.Stress)}% Stress) from {prevTeacher.Name}'s room.";
            }
            else if (stu.Energy >= 74 && stu.Stress <= 30)
            {
                status = "energized";
                note = $"Arrived fresh & energized ({MathF.Round(stu.Energy)}% Energy) from {prevTeacher.Name}'s room!";
            }

            stu.LastPeriodDelta = new LastPeriodDelta
            {
                EnergyDelta = (int)MathF.Round(stu.Energy - 80),
                StressDelta = (int)MathF.Round(stu.Stress - 15),
                FromSide = previousSide,
                Reason = note
            };
            stu.RoomSide = nextSide;
            stu.Seated = false;
            stu.DeskId = null;
            stu.Emote = status == "stressed" ? StudentEmote.Stressed : status == "energized" ? StudentEmote.Calm : StudentEmote.None;
            stu.EmoteTimer = 3.0f;
            var nextOrigin = Constants.RoomOrigins[nextSide];
            stu.TargetX = nextOrigin.X + 3.5f + ((float)rng() - 0.5f) * 2;
            stu.TargetY = nextOrigin.Y + 3.5f + ((float)rng() - 0.5f) * 2;
            ripples.Add(new RotationRippleEntry
            {
                StudentId = stu.Id,
                StudentName = stu.Name,
                Trait = stu.Trait,
                ArrivingSide = nextSide,
                Energy = (int)MathF.Round(stu.Energy),
                Stress = (int)MathF.Round(stu.Stress),
                Status = status,
                Note = note
            });
        }

        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var incoming = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, incoming);
        }

        state.RotationRipples = ripples;
        state.Airplanes.Clear();
        state.Phase = GamePhase.Rotation;
    }

    public static void StepRotationAnimation(GameState state, float dt)
    {
        if (state.Phase != GamePhase.Rotation) return;
        state.Elapsed += dt;
        foreach (var stu in state.Students)
        {
            WalkStudentToRoomTarget(stu, dt * 1.15f);
        }
        SeparateWalkingStudents(state.Students);
        SeparateWalkingStudents(state.Students);
    }

    public static void AdvanceToNextPeriodLayout(GameState state)
    {
        state.Period += 1;
        state.Forecast = PickForecastForPeriod(state.Term, state.Period);
        state.Teachers[RoomSide.Left].Ready = false;
        state.Teachers[RoomSide.Right].Ready = false;
        state.Teachers[RoomSide.Left].PopQuizzesUsed = 0;
        state.Teachers[RoomSide.Right].PopQuizzesUsed = 0;
        state.Phase = GamePhase.Layout;
    }

    public static List<UpgradeCard> SelectUpgradeOptions(IReadOnlyList<FurnitureItem> furniture, int term)
    {
        var ownedTypes = furniture.Select(f => f.Type).ToHashSet();
        var gadgets = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Gadget).ToList();
        var buffs = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Buff).ToList();
        var campus = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Campus).ToList();
        var sortedGadgets = gadgets.OrderBy(a => a.FurnitureType != null && ownedTypes.Contains(a.FurnitureType.Value) ? 1 : 0).ToList();
        var pick1 = sortedGadgets[(term - 1) % sortedGadgets.Count];
        var pick2 = sortedGadgets.FirstOrDefault(g => g.Id != pick1.Id && g.FurnitureType != null && !ownedTypes.Contains(g.FurnitureType.Value))
                    ?? buffs[(term - 1) % buffs.Count];
        var pick3 = campus[(term - 1) % campus.Count];
        return [pick1, pick2, pick3];
    }

    public static ExamDaySummary FinishTermAndBuildExamDay(GameState state)
    {
        var studentResults = state.Students.Select(stu =>
        {
            var composureBonus = (int)MathF.Round(Clamp((stu.Energy - stu.Stress * 0.65f) * 0.08f, -6, 8));
            return new StudentExamResult
            {
                StudentId = stu.Id,
                StudentName = stu.Name,
                Trait = stu.Trait,
                LeftScore = (int)MathF.Round(Clamp(stu.MasteryBySide[RoomSide.Left] + composureBonus, 0, 100)),
                RightScore = (int)MathF.Round(Clamp(stu.MasteryBySide[RoomSide.Right] + composureBonus, 0, 100)),
                ComposureBonus = composureBonus
            };
        }).ToList();

        var count = Math.Max(1, studentResults.Count);
        var leftAvgScore = (int)MathF.Round(studentResults.Sum(r => r.LeftScore) / (float)count);
        var rightAvgScore = (int)MathF.Round(studentResults.Sum(r => r.RightScore) / (float)count);
        var leftHonorsCount = studentResults.Count(r => r.LeftScore >= 75);
        var rightHonorsCount = studentResults.Count(r => r.RightScore >= 75);

        var winner = "tie";
        if (leftAvgScore > rightAvgScore) winner = "left";
        else if (rightAvgScore > leftAvgScore) winner = "right";
        else if (leftHonorsCount > rightHonorsCount) winner = "left";
        else if (rightHonorsCount > leftHonorsCount) winner = "right";

        var schoolPrestigeEarned = (int)MathF.Round((leftAvgScore + rightAvgScore) * 0.85f) + (leftHonorsCount + rightHonorsCount) * 6;
        state.SchoolPrestige += schoolPrestigeEarned;
        var leftGoldEarned = (int)MathF.Round(leftAvgScore * 1.4f) + (winner == "left" ? 35 : 15);
        var rightGoldEarned = (int)MathF.Round(rightAvgScore * 1.4f) + (winner == "right" ? 35 : 15);
        state.Teachers[RoomSide.Left].Gold += leftGoldEarned;
        state.Teachers[RoomSide.Right].Gold += rightGoldEarned;

        var summary = new ExamDaySummary
        {
            Term = state.Term,
            LeftAvgScore = leftAvgScore,
            RightAvgScore = rightAvgScore,
            LeftHonorsCount = leftHonorsCount,
            RightHonorsCount = rightHonorsCount,
            Winner = winner,
            SchoolPrestigeEarned = schoolPrestigeEarned,
            TotalSchoolPrestige = state.SchoolPrestige,
            LeftGoldEarned = leftGoldEarned,
            RightGoldEarned = rightGoldEarned,
            StudentResults = studentResults,
            Heatmaps = new Dictionary<RoomSide, List<HeatmapTile>>
            {
                [RoomSide.Left] = BuildHeatmapTiles(state.Classrooms[RoomSide.Left].HeatmapAccum),
                [RoomSide.Right] = BuildHeatmapTiles(state.Classrooms[RoomSide.Right].HeatmapAccum)
            },
            UpgradeOptions = SelectUpgradeOptions(state.Classrooms[state.LocalSide].Furniture, state.Term)
        };

        state.ExamSummary = summary;
        state.SelectedUpgradeBySide = new Dictionary<RoomSide, string?> { [RoomSide.Left] = null, [RoomSide.Right] = null };
        state.Phase = GamePhase.Exam;
        return summary;
    }

    public static void ApplyUpgradeToSide(GameState state, RoomSide side, UpgradeCard card)
    {
        var room = state.Classrooms[side];
        var teacher = state.Teachers[side];
        switch (card.EffectKey)
        {
            case UpgradeEffectKey.AddFan: room.Inventory.Add(FurnitureType.Fan); break;
            case UpgradeEffectKey.AddDivider: room.Inventory.Add(FurnitureType.Divider); break;
            case UpgradeEffectKey.AddBench: room.Inventory.Add(FurnitureType.Bench); break;
            case UpgradeEffectKey.AddEspresso: room.Inventory.Add(FurnitureType.Espresso); break;
            case UpgradeEffectKey.AddPlant: room.Inventory.Add(FurnitureType.Plant); break;
            case UpgradeEffectKey.SpeedSneakers: teacher.SpeedBonus += 0.2f; break;
            case UpgradeEffectKey.CampusCafeteria: state.CampusUpgrades.CafeteriaLevel += 1; break;
            case UpgradeEffectKey.CampusLibrary: state.CampusUpgrades.LibraryLevel += 1; break;
            case UpgradeEffectKey.CampusCourtyard: state.CampusUpgrades.CourtyardLevel += 1; break;
            default: throw new ArgumentOutOfRangeException(nameof(card), card.EffectKey, null);
        }
        state.SelectedUpgradeBySide[side] = card.Id;
    }

    public static void StartNextTerm(GameState state)
    {
        state.Term += 1;
        state.Period = 1;
        state.Forecast = PickForecastForPeriod(state.Term, 1);
        state.ExamSummary = null;
        state.RotationRipples = [];
        state.SelectedUpgradeBySide = new Dictionary<RoomSide, string?> { [RoomSide.Left] = null, [RoomSide.Right] = null };
        state.Classrooms[RoomSide.Left].HeatmapAccum = [];
        state.Classrooms[RoomSide.Right].HeatmapAccum = [];
        state.Teachers[RoomSide.Left].Ready = false;
        state.Teachers[RoomSide.Right].Ready = false;
        state.Teachers[RoomSide.Left].PopQuizzesUsed = 0;
        state.Teachers[RoomSide.Right].PopQuizzesUsed = 0;

        var baseEnergy = Clamp(86 + state.CampusUpgrades.CafeteriaLevel * 10, 86, 100);
        foreach (var stu in state.Students)
        {
            stu.RoomSide = stu.Group == "A" ? RoomSide.Left : RoomSide.Right;
            stu.Energy = baseEnergy;
            stu.Stress = Math.Max(4, 12 - state.CampusUpgrades.CourtyardLevel * 4);
            stu.Focus = 90;
            stu.MasteryBySide = new Dictionary<RoomSide, float> { [RoomSide.Left] = 10, [RoomSide.Right] = 10 };
            stu.Emote = StudentEmote.None;
            stu.EmoteTimer = 0;
            stu.LastPeriodDelta = null;
            stu.Seated = false;
        }

        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, roomStudents);
        }
        state.Phase = GamePhase.Layout;
    }

    private static void PlaceInHallway(GameState state, RoomSide side)
    {
        var list = state.Students.Where(s => s.RoomSide == side).ToList();
        var desks = state.Classrooms[side].Furniture.Where(f => f.Type == FurnitureType.Desk).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var student = list[i];
            var assignedDesk = desks.FirstOrDefault(d => d.AssignedStudentId == student.Id) ?? (i < desks.Count ? desks[i] : null);
            student.DeskId = assignedDesk?.Id;
            student.Seated = false;
            student.Emote = StudentEmote.None;
            student.EmoteTimer = 0;
            student.HandRaisedTimer = 0;
            student.SleepTimer = 0;
            student.ChatterTimer = 0;
            student.ClownCooldown = 3.2f + (i * 1.4f) % 4;
            if (state.CampusUpgrades.CafeteriaLevel > 0)
            {
                student.Energy = Clamp(student.Energy + 10 * state.CampusUpgrades.CafeteriaLevel, 20, 100);
            }
            var colOffset = side == RoomSide.Left ? -0.7f : 0.7f;
            student.WorldX = Constants.Hallway.CenterX + colOffset;
            student.WorldY = 4.4f + i * 1.15f;
            if (assignedDesk != null)
            {
                var w = Constants.LocalToWorld(side, assignedDesk.X, assignedDesk.Y);
                student.TargetX = w.X + 0.5f;
                student.TargetY = w.Y + 0.52f;
            }
            else
            {
                var origin = Constants.RoomOrigins[side];
                student.TargetX = origin.X + 3.5f;
                student.TargetY = origin.Y + 3.5f;
            }
        }
    }

    private static bool MoveStudentToward(StudentState student, float destX, float destY, float speed, float dt)
    {
        var dx = destX - student.WorldX;
        var dy = destY - student.WorldY;
        var dist = Hypot(dx, dy);
        if (dist <= speed * dt + 0.05f)
        {
            student.WorldX = destX;
            student.WorldY = destY;
            return true;
        }
        student.WorldX += dx / dist * speed * dt;
        student.WorldY += dy / dist * speed * dt;
        student.WalkPhase += dt * 10;
        student.Facing = Math.Abs(dx) >= Math.Abs(dy) ? (dx > 0 ? Direction.E : Direction.W) : (dy > 0 ? Direction.S : Direction.N);
        return false;
    }

    private static float StudentLaneOffset(StudentState student)
    {
        var hash = 0;
        for (var i = 0; i < student.Id.Length; i++) hash = (hash + student.Id[i] * (i + 3)) % 7;
        return (hash - 3) * 0.12f;
    }

    private static void SeparateWalkingStudents(List<StudentState> students)
    {
        const float minDist = 1.02f;
        for (var i = 0; i < students.Count; i++)
        {
            var a = students[i];
            if (a.Seated) continue;
            for (var j = i + 1; j < students.Count; j++)
            {
                var b = students[j];
                if (b.Seated) continue;
                var dx = b.WorldX - a.WorldX;
                var dy = b.WorldY - a.WorldY;
                var dist = Hypot(dx, dy);
                if (dist >= minDist) continue;
                var nx = dist < 0.001f ? (i % 2 == 0 ? 1 : -1) : dx / dist;
                var ny = dist < 0.001f ? 0 : dy / dist;
                var push = (minDist - Math.Max(dist, 0.001f)) / 2;
                a.WorldX -= nx * push;
                a.WorldY -= ny * push;
                b.WorldX += nx * push;
                b.WorldY += ny * push;
            }
            foreach (var seated in students)
            {
                if (!seated.Seated) continue;
                var dx = a.WorldX - seated.WorldX;
                var dy = a.WorldY - seated.WorldY;
                var dist = Hypot(dx, dy);
                if (dist >= minDist) continue;
                var nx = dist < 0.001f ? 1 : dx / dist;
                var ny = dist < 0.001f ? 0 : dy / dist;
                var push = minDist - Math.Max(dist, 0.001f);
                a.WorldX += nx * push;
                a.WorldY += ny * push;
            }
            a.WorldX = Math.Clamp(a.WorldX, 0.6f, 23.4f);
            a.WorldY = Math.Clamp(a.WorldY, 3.4f, 16.4f);
        }
    }

    private static bool WalkStudentToRoomTarget(StudentState student, float dt)
    {
        var door = Constants.Doorways[student.RoomSide];
        var doorInsideX = student.RoomSide == RoomSide.Left ? door.WallX - 0.65f : door.WallX + 0.65f;
        var doorCenterY = (door.MinY + door.MaxY) / 2f + 0.5f + StudentLaneOffset(student);
        const float speed = 3.85f;
        var inWrongHorizontalZone = student.RoomSide == RoomSide.Left
            ? student.WorldX > door.WallX - 0.45f
            : student.WorldX < door.WallX + 0.45f;
        if (inWrongHorizontalZone)
        {
            if (Math.Abs(student.WorldY - doorCenterY) > 0.75f && Math.Abs(student.WorldX - door.WallX) < 1.3f)
            {
                MoveStudentToward(student, student.WorldX, doorCenterY, speed, dt);
            }
            else
            {
                MoveStudentToward(student, doorInsideX, doorCenterY, speed, dt);
            }
            return false;
        }
        return MoveStudentToward(student, student.TargetX, student.TargetY, speed, dt);
    }

    private static void AddFloatingEffect(GameState state, float worldX, float worldY, string text, string color, float duration = 1.35f)
    {
        state.Effects.Add(new FloatingEffect { Id = Uid("fx"), WorldX = worldX, WorldY = worldY, Text = text, Color = color, Duration = duration });
    }

    private static void AddHeatmapSample(GameState state, RoomSide side, int localX, int localY, float amount, string reason)
    {
        var key = $"{localX},{localY}";
        var room = state.Classrooms[side];
        if (!room.HeatmapAccum.TryGetValue(key, out var existing))
        {
            room.HeatmapAccum[key] = new HeatmapAccum
            {
                Score = amount,
                WaitTime = reason == "Waited for help" ? amount : 0,
                StressLoss = reason != "Waited for help" ? amount : 0,
                Reason = reason
            };
        }
        else
        {
            existing.Score += amount;
            if (reason == "Waited for help") existing.WaitTime += amount;
            else existing.StressLoss += amount;
            existing.Reason = existing.WaitTime >= existing.StressLoss ? "Waited for help" : reason;
        }
    }

    private static List<HeatmapTile> BuildHeatmapTiles(Dictionary<string, HeatmapAccum> accum)
    {
        var tiles = new List<HeatmapTile>();
        foreach (var (key, entry) in accum)
        {
            var parts = key.Split(',');
            if (entry.Score > 0.25f)
            {
                tiles.Add(new HeatmapTile
                {
                    X = int.Parse(parts[0]),
                    Y = int.Parse(parts[1]),
                    Score = MathF.Round(entry.Score * 10) / 10f,
                    TopReason = entry.Reason
                });
            }
        }
        tiles.Sort((a, b) => b.Score.CompareTo(a.Score));
        return tiles;
    }

    private static string Uid(string prefix) => $"{prefix}_{Interlocked.Increment(ref _uid):x}";
    private static float Clamp(float val, float min, float max) => Math.Clamp(val, min, max);
    private static float Hypot(float x, float y) => MathF.Sqrt(x * x + y * y);
}
