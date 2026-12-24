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
            teacher.WorldY = origin.Y + 1.9f;
            teacher.Facing = Direction.S;
            teacher.DashCooldown = 0;
            teacher.DashActiveTimer = 0;
            teacher.PopQuizCooldown = 0;
            teacher.PopQuizFlashTimer = 0;
            teacher.ChannelingBoardTimer = 0;
            teacher.InteractAnimTimer = 0;
            teacher.Ready = false;
            teacher.HelpCombo = 0;
            teacher.HelpComboTimer = 0;

            var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, roomStudents);
        }

        var colliders = WorldCollision.Colliders(state);
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var teacher = state.Teachers[side];
            (teacher.WorldX, teacher.WorldY) = WorldCollision.NearestFree(teacher.WorldX, teacher.WorldY, colliders);
        }

        PlaceInHallway(state, RoomSide.Left, colliders);
        PlaceInHallway(state, RoomSide.Right, colliders);

        state.Airplanes.Clear();
        state.Effects.Clear();
        state.DustPuffs.Clear();
        state.TimeRemaining = state.PeriodDuration;
        state.ActiveEvent = PickPeriodEvent(state, rng);
        state.PeriodGoal = Constants.PeriodGoalFor(state.Forecast, state.ActiveEvent, state.Term, state.Period);
        if (state.TutorialActive && state.Term == 1 && state.Period == 1)
        {
            state.TutorialStep = Math.Max(state.TutorialStep, 3);
        }
        if (state.ActiveEvent != null)
        {
            state.ToastMessage = state.ActiveEvent.Title + ": " + state.ActiveEvent.Description;
            state.ToastTimer = 3.4f;
        }
        state.Phase = GamePhase.Period;
    }

    public static PeriodEventState? PickPeriodEvent(GameState state, Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        if (state.Term == 1 && state.Period == 1) return null;
        var pressure = Constants.TermPressure(state.Term);
        if (rng() > Math.Min(0.92f, 0.55f + pressure * 0.12f)) return null;
        var info = Constants.PeriodEvents[(int)(rng() * Constants.PeriodEvents.Length) % Constants.PeriodEvents.Length];
        return new PeriodEventState
        {
            Id = info.Id,
            Title = info.Title,
            Description = info.Description,
            TimeRemaining = Math.Min(18f, state.PeriodDuration * 0.45f),
            Resolved = false
        };
    }

    public static bool TriggerPopQuiz(GameState state, RoomSide side, List<SimSoundEvent> events)
    {
        var teacher = state.Teachers[side];
        if (teacher.PopQuizCooldown > 0) return false;

        teacher.PopQuizCooldown = 15;
        teacher.PopQuizFlashTimer = 1.15f;
        teacher.PopQuizzesUsed += 1;

        var stressFactor = Math.Max(0.55f, 1 - state.CampusUpgrades.CourtyardLevel * 0.15f);
        var room = state.Students.Where(s => s.RoomSide == side).ToList();
        var avgFocus = room.Count == 0 ? 50f : room.Average(s => s.Focus);
        var focused = avgFocus >= 70;
        var masteryGain = focused ? 18f : 10f;
        var energyHit = focused ? 14f : 20f;
        var stressHit = focused ? 14f : 24f;
        foreach (var stu in room)
        {
            stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + masteryGain, 0, 100);
            stu.Energy = Clamp(stu.Energy - energyHit, 5, 100);
            stu.Stress = Clamp(stu.Stress + MathF.Round(stressHit * stressFactor), 0, 100);
            stu.Emote = StudentEmote.Stressed;
            stu.EmoteTimer = 2.0f;
            AddFloatingEffect(state, stu.WorldX, stu.WorldY - 0.6f, focused ? $"+{(int)masteryGain} Sharp quiz!" : $"+{(int)masteryGain} Quiz", "#e8a838", 1.4f);
        }

        state.ToastMessage = focused
            ? $"{teacher.Name} timed a sharp Pop Quiz! Class was focused."
            : $"{teacher.Name} dropped a Pop Quiz on a tired class.";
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

        var helpRange = 2.4f + teacher.InteractRangeBonus;
        var planeIdx = state.Airplanes.FindIndex(p =>
            p.RoomSide == side &&
            (Hypot(p.X - teacher.WorldX, p.Y - teacher.WorldY) <= 2.3f + teacher.InteractRangeBonus ||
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
            RegisterHelpCombo(state, teacher, side, events);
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
            var withinRange = dTeacher <= helpRange || (clickWorld != null && dRef <= 1.4f && dTeacher <= 4.5f + teacher.InteractRangeBonus);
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
                var comboBonus = RegisterHelpCombo(state, teacher, side, events);
                var gain = 12 + comboBonus;
                bestUrgent.MasteryBySide[side] = Clamp(bestUrgent.MasteryBySide[side] + gain, 0, 100);
                bestUrgent.Focus = Clamp(bestUrgent.Focus + 10, 0, 100);
                bestUrgent.Stress = Clamp(bestUrgent.Stress - 6, 0, 100);
                bestUrgent.Emote = StudentEmote.Mastery;
                bestUrgent.EmoteTimer = 1.4f;
                bestUrgent.HandRaisedTimer = 0;
                teacher.HandsAnswered += 1;
                AddFloatingEffect(state, bestUrgent.WorldX, bestUrgent.WorldY - 0.65f, comboBonus > 0 ? $"+{gain:0} Combo x{teacher.HelpCombo}" : $"+{gain:0} Mastery", "#f4c542", 1.4f);
                if (state.ActiveEvent?.Id == PeriodEventId.InspectorVisit)
                {
                    state.SchoolPrestige += 2;
                }
                if (state.TutorialActive && state.TutorialStep <= 3) state.TutorialStep = 4;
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
                RegisterHelpCombo(state, teacher, side, events);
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
                if (teacher.QuietVoiceBonus > 0)
                {
                    foreach (var other in roomStudents.Where(s => s.Id != bestUrgent.Id && s.Trait == StudentTrait.Chatterbox))
                    {
                        if (Hypot(other.WorldX - bestUrgent.WorldX, other.WorldY - bestUrgent.WorldY) > 2.4f) continue;
                        other.Stress = Clamp(other.Stress - 8 * teacher.QuietVoiceBonus, 0, 100);
                        other.Focus = Clamp(other.Focus + 8, 0, 100);
                        if (other.Emote == StudentEmote.Chatting)
                        {
                            other.Emote = StudentEmote.Calm;
                            other.EmoteTimer = 1.0f;
                            other.ChatterTimer = 0;
                        }
                    }
                }
                RegisterHelpCombo(state, teacher, side, events);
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
                var bonus = (int)MathF.Round((5.5f + teacher.BoardLectureBonus) * state.Forecast.BoardBonusMult);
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

        var waiting = roomStudents.FirstOrDefault(s => s.Emote is StudentEmote.HandRaised or StudentEmote.Sleeping or StudentEmote.Chatting or StudentEmote.Clown);
        AddFloatingEffect(state, teacher.WorldX, teacher.WorldY - 0.7f, waiting != null ? "Too far!" : "All calm", "#d9534f", 0.9f);
        return false;
    }

    private static float RegisterHelpCombo(GameState state, TeacherState teacher, RoomSide side, List<SimSoundEvent> events)
    {
        if (teacher.HelpComboTimer > 0) teacher.HelpCombo += 1;
        else teacher.HelpCombo = 1;
        teacher.HelpComboTimer = Constants.HelpComboWindow;
        teacher.BestCombo = Math.Max(teacher.BestCombo, teacher.HelpCombo);
        var bonus = teacher.HelpCombo >= 2 ? teacher.HelpCombo * (1f + teacher.ComboBonus) : 0f;
        if (teacher.HelpCombo >= 2)
        {
            foreach (var stu in state.Students.Where(s => s.RoomSide == side && s.Seated))
            {
                stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + bonus * 0.15f, 0, 100);
            }
            events.Add(SimSoundEvent.Combo);
        }
        return bonus;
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
        if (teacher.HelpComboTimer > 0)
        {
            teacher.HelpComboTimer = Math.Max(0, teacher.HelpComboTimer - dt);
            if (teacher.HelpComboTimer == 0) teacher.HelpCombo = 0;
        }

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
            (teacher.WorldX, teacher.WorldY) = WorldCollision.Move(teacher.WorldX, teacher.WorldY, mx * speed * dt, my * speed * dt, WorldCollision.Colliders(state));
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

        TickPeriodEvent(state, dt, events, rng);

        var libraryBonus = 1 + state.CampusUpgrades.LibraryLevel * 0.12f;
        var courtyardStressMult = Math.Max(0.55f, 1 - state.CampusUpgrades.CourtyardLevel * 0.15f);
        var cafeteriaDrainMult = Math.Max(0.6f, 1 - state.CampusUpgrades.CafeteriaLevel * 0.18f);
        var pressure = Constants.TermPressure(state.Term);
        var eventId = state.ActiveEvent is { Resolved: false } ? state.ActiveEvent.Id : PeriodEventId.None;

        var colliders = WorldCollision.Colliders(state);
        var nav = WorldCollision.NavGrid(colliders);
        foreach (var stu in state.Students)
        {
            if (!stu.Seated)
            {
                if (StepStandUp(stu, dt)) continue;
                var arrived = WalkStudentToRoomTarget(stu, dt, nav, colliders);
                if (arrived)
                {
                    stu.Seated = true;
                    var desk = state.Classrooms[stu.RoomSide].Furniture.FirstOrDefault(f => f.Id == stu.DeskId);
                    if (desk != null) BeginSitting(stu, desk);
                    else stu.Facing = Direction.N;
                }
                continue;
            }
            StepSitDown(stu, dt);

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
            if (eventId == PeriodEventId.PizzaParty) traitDrain *= 0.55f;
            var netEnergy = (mods.EnergyRate * 0.6f - traitDrain * cafeteriaDrainMult * pressure) * dt;
            stu.Energy = Clamp(stu.Energy + netEnergy, 5, 100);

            var distractionStress = mods.DistractionRate * 1.15f * courtyardStressMult * pressure;
            if (eventId == PeriodEventId.FireDrill) distractionStress += 1.4f;
            if (eventId == PeriodEventId.PizzaParty && stu.Trait == StudentTrait.Chatterbox) distractionStress += 0.8f;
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
                    sleepChanceBase *= pressure;
                    if (sleepChanceBase > 0 && rng() < sleepChanceBase * dt)
                    {
                        stu.Emote = StudentEmote.Sleeping;
                        stu.SleepTimer = 0;
                    }
                }

                if (stu.Emote == StudentEmote.None && stu.Trait == StudentTrait.Chatterbox && mods.DistractionRate > 0)
                {
                    var chatChance = 0.065f * state.Forecast.ChatterRateMult * pressure;
                    if (eventId == PeriodEventId.PizzaParty) chatChance *= 1.45f;
                    if (rng() < chatChance * dt)
                    {
                        stu.Emote = StudentEmote.Chatting;
                        stu.ChatterTimer = 0;
                    }
                }

                if (stu.Emote == StudentEmote.None)
                {
                    var handChance = stu.Trait == StudentTrait.Struggler ? 0.12f : stu.Trait == StudentTrait.Overachiever ? 0.08f : 0.05f;
                    if (eventId == PeriodEventId.InspectorVisit) handChance *= 1.7f;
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
                if (eventId == PeriodEventId.HallwayNoise) clownRate *= 1.7f;
                clownRate *= pressure;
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
                var eventMastery = 1f;
                if (eventId == PeriodEventId.FireDrill) eventMastery = 0.72f;
                if (eventId == PeriodEventId.StarStudent && stu.Trait == StudentTrait.Overachiever && stu.Focus >= 70) eventMastery = 1.4f;
                var gain = baseMasteryRate * mods.MasteryMult * libraryBonus * focusFactor * waitingPenalty * eventMastery * dt;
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

        SeparateWalkingStudents(state.Students, colliders);
        SeparateWalkingStudents(state.Students, colliders);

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
        var colliders = WorldCollision.Colliders(state);
        var nav = WorldCollision.NavGrid(colliders);
        foreach (var stu in state.Students)
        {
            if (StepStandUp(stu, dt)) continue;
            WalkStudentToRoomTarget(stu, dt * 1.15f, nav, colliders);
        }
        SeparateWalkingStudents(state.Students, colliders);
        SeparateWalkingStudents(state.Students, colliders);
    }

    public static void AdvanceToNextPeriodLayout(GameState state)
    {
        state.Period += 1;
        state.Forecast = PickForecastForPeriod(state.Term, state.Period);
        state.Teachers[RoomSide.Left].Ready = false;
        state.Teachers[RoomSide.Right].Ready = false;
        state.Teachers[RoomSide.Left].PopQuizzesUsed = 0;
        state.Teachers[RoomSide.Right].PopQuizzesUsed = 0;
        state.ActiveEvent = null;
        state.PeriodGoal = Constants.PeriodGoalFor(state.Forecast, null, state.Term, state.Period);
        if (state.TutorialActive && state.Term == 1) state.TutorialStep = 2;
        state.Phase = GamePhase.Layout;
    }

    public static List<UpgradeCard> SelectUpgradeOptions(IReadOnlyList<FurnitureItem> furniture, int term, int rerolls = 0)
    {
        var ownedTypes = furniture.Select(f => f.Type).ToHashSet();
        var gadgets = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Gadget).ToList();
        var buffs = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Buff).ToList();
        var campus = Constants.UpgradePool.Where(u => u.Category == UpgradeCategory.Campus).ToList();
        var sortedGadgets = gadgets.OrderBy(a => a.FurnitureType != null && ownedTypes.Contains(a.FurnitureType.Value) ? 1 : 0).ToList();
        var salt = term + rerolls * 3;
        var pick1 = sortedGadgets[(salt - 1) % sortedGadgets.Count];
        var pick2 = buffs[(salt - 1) % buffs.Count];
        var unusedGadget = sortedGadgets.FirstOrDefault(g => g.Id != pick1.Id && g.FurnitureType != null && !ownedTypes.Contains(g.FurnitureType.Value));
        if (unusedGadget != null && rerolls % 2 == 0) pick2 = unusedGadget;
        var pick3 = campus[(salt - 1) % campus.Count];
        if (term >= 3 && rerolls == 0)
        {
            pick3 = buffs[(salt + 1) % buffs.Count];
            if (pick3.Id == pick2.Id) pick3 = campus[(salt - 1) % campus.Count];
        }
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
        var leftHonorsNeed = Constants.HonorsThreshold - (int)MathF.Round(state.Teachers[RoomSide.Left].HonorBonus);
        var rightHonorsNeed = Constants.HonorsThreshold - (int)MathF.Round(state.Teachers[RoomSide.Right].HonorBonus);
        var leftHonorsCount = studentResults.Count(r => r.LeftScore >= leftHonorsNeed);
        var rightHonorsCount = studentResults.Count(r => r.RightScore >= rightHonorsNeed);

        var winner = "tie";
        if (leftAvgScore > rightAvgScore) winner = "left";
        else if (rightAvgScore > leftAvgScore) winner = "right";
        else if (leftHonorsCount > rightHonorsCount) winner = "left";
        else if (rightHonorsCount > leftHonorsCount) winner = "right";

        if (winner == "left") state.YearLeftWins += 1;
        else if (winner == "right") state.YearRightWins += 1;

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
            UpgradeOptions = SelectUpgradeOptions(state.Classrooms[state.LocalSide].Furniture, state.Term, state.RerollsUsed),
            YearFinale = state.Term >= Constants.TermsPerYear,
            YearLeftWins = state.YearLeftWins,
            YearRightWins = state.YearRightWins
        };

        state.ExamSummary = summary;
        state.SelectedUpgradeBySide = new Dictionary<RoomSide, string?> { [RoomSide.Left] = null, [RoomSide.Right] = null };
        state.ExamRevealTimer = 0;
        state.ExamRevealCount = 0;
        state.ActiveEvent = null;
        if (state.TutorialActive && state.Term == 1) state.TutorialStep = 5;
        state.Phase = GamePhase.Exam;
        return summary;
    }

    public static void StepExamReveal(GameState state, float dt)
    {
        if (state.Phase != GamePhase.Exam || state.ExamSummary == null) return;
        state.ExamRevealTimer += dt;
        var total = Math.Max(1, state.ExamSummary.StudentResults.Count);
        state.ExamRevealCount = Math.Min(total, (int)MathF.Floor(state.ExamRevealTimer * 6f));
    }

    public static bool TryRerollUpgrades(GameState state, RoomSide side)
    {
        if (state.Phase != GamePhase.Exam || state.ExamSummary == null) return false;
        var teacher = state.Teachers[side];
        if (teacher.Gold < Constants.GoldRerollCost) return false;
        teacher.Gold -= Constants.GoldRerollCost;
        state.RerollsUsed += 1;
        state.ExamSummary.UpgradeOptions = SelectUpgradeOptions(state.Classrooms[side].Furniture, state.Term, state.RerollsUsed);
        state.SelectedUpgradeBySide[side] = null;
        state.ToastMessage = "New upgrade cards dealt.";
        state.ToastTimer = 2.2f;
        return true;
    }

    public static bool TryBuyGadget(GameState state, RoomSide side)
    {
        if (state.Phase != GamePhase.Exam) return false;
        var teacher = state.Teachers[side];
        if (teacher.Gold < Constants.GoldGadgetCost) return false;
        teacher.Gold -= Constants.GoldGadgetCost;
        var owned = state.Classrooms[side].Furniture.Select(f => f.Type).ToHashSet();
        FurnitureType[] gadgets = [FurnitureType.Fan, FurnitureType.Divider, FurnitureType.Bench, FurnitureType.Bookshelf];
        var pick = FurnitureType.Divider;
        foreach (var gadget in gadgets)
        {
            if (!owned.Contains(gadget))
            {
                pick = gadget;
                break;
            }
        }
        state.Classrooms[side].Inventory.Add(pick);
        state.ToastMessage = $"Bought a {Constants.FurnitureCatalog[pick].Name}.";
        state.ToastTimer = 2.2f;
        return true;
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
            case UpgradeEffectKey.LessonPlan: teacher.BoardLectureBonus += 3f; break;
            case UpgradeEffectKey.HallPass: teacher.InteractRangeBonus += 0.7f; break;
            case UpgradeEffectKey.ComboChalk: teacher.ComboBonus += 2f; break;
            case UpgradeEffectKey.QuietVoice: teacher.QuietVoiceBonus += 1f; break;
            case UpgradeEffectKey.GoldStarChart: teacher.HonorBonus += 5f; break;
            case UpgradeEffectKey.AddBookshelf: room.Inventory.Add(FurnitureType.Bookshelf); break;
            default: throw new ArgumentOutOfRangeException(nameof(card), card.EffectKey, null);
        }
        state.SelectedUpgradeBySide[side] = card.Id;
        if (state.TutorialActive) state.TutorialActive = false;
    }

    public static void StartNextTerm(GameState state)
    {
        if (state.Term >= Constants.TermsPerYear)
        {
            BeginYearFinale(state);
            return;
        }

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
        state.RerollsUsed = 0;
        state.ActiveEvent = null;
        state.PeriodGoal = Constants.PeriodGoalFor(state.Forecast, null, state.Term, 1);
        if (state.Term > 1) state.TutorialActive = false;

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
            ClearSeat(stu);
        }

        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, roomStudents);
        }
        state.Phase = GamePhase.Layout;
    }

    public static void BeginYearFinale(GameState state)
    {
        var winner = "tie";
        if (state.YearLeftWins > state.YearRightWins) winner = "left";
        else if (state.YearRightWins > state.YearLeftWins) winner = "right";
        state.YearSummary = new YearSummary
        {
            Year = state.Year,
            LeftWins = state.YearLeftWins,
            RightWins = state.YearRightWins,
            Winner = winner,
            TotalPrestige = state.SchoolPrestige
        };
        state.ExamSummary = null;
        state.Phase = GamePhase.Finale;
    }

    public static void StartNextYear(GameState state)
    {
        state.Year += 1;
        state.Term = 1;
        state.Period = 1;
        state.YearLeftWins = 0;
        state.YearRightWins = 0;
        state.YearSummary = null;
        state.TutorialActive = false;
        state.Forecast = PickForecastForPeriod(1, 1);
        state.ExamSummary = null;
        state.RotationRipples = [];
        state.SelectedUpgradeBySide = new Dictionary<RoomSide, string?> { [RoomSide.Left] = null, [RoomSide.Right] = null };
        state.Classrooms[RoomSide.Left].HeatmapAccum = [];
        state.Classrooms[RoomSide.Right].HeatmapAccum = [];
        state.Teachers[RoomSide.Left].Ready = false;
        state.Teachers[RoomSide.Right].Ready = false;
        state.RerollsUsed = 0;
        state.PeriodGoal = Constants.PeriodGoalFor(state.Forecast, null, 1, 1);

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
            ClearSeat(stu);
        }

        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
            state.Classrooms[side].Furniture = LayoutEngine.AutoSeatStudentsInRoom(state.Classrooms[side].Furniture, roomStudents);
        }
        state.Phase = GamePhase.Layout;
    }

    public static string TutorialPrompt(GameState state)
    {
        if (!state.TutorialActive) return "";
        return state.TutorialStep switch
        {
            1 => "First term: read the forecast, then split chatterboxes who sit together.",
            2 => "Seat kids so green links grow and red links break. Then ring the bell.",
            3 => "Walk to a raised hand and press Space. A streak builds a combo.",
            4 => "Keep helping. Watch the race banner at the top of the screen.",
            5 => "Exam Day: pick an upgrade that fits the room you just taught.",
            _ => "Keep the class moving. The year ends after term 4."
        };
    }

    private static void TickPeriodEvent(GameState state, float dt, List<SimSoundEvent> events, Func<double> rng)
    {
        var ev = state.ActiveEvent;
        if (ev == null || ev.Resolved) return;
        ev.TimeRemaining -= dt;
        if (ev.Id == PeriodEventId.SurpriseQuiz && ev.TimeRemaining < 16f && !ev.Resolved)
        {
            foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
            {
                foreach (var stu in state.Students.Where(s => s.RoomSide == side && s.Seated))
                {
                    stu.MasteryBySide[side] = Clamp(stu.MasteryBySide[side] + 8, 0, 100);
                    stu.Energy = Clamp(stu.Energy - 8, 5, 100);
                }
            }
            ev.Resolved = true;
            events.Add(SimSoundEvent.PeriodEvent);
            state.ToastMessage = "Surprise Quiz landed in both rooms.";
            state.ToastTimer = 2.4f;
        }
        if (ev.TimeRemaining <= 0)
        {
            if (ev.Id == PeriodEventId.StarStudent)
            {
                foreach (var stu in state.Students.Where(s => s.Trait == StudentTrait.Overachiever && s.Focus >= 70))
                {
                    stu.MasteryBySide[stu.RoomSide] = Clamp(stu.MasteryBySide[stu.RoomSide] + 10, 0, 100);
                    AddFloatingEffect(state, stu.WorldX, stu.WorldY - 0.6f, "+10 Star!", "#f4c542", 1.3f);
                }
            }
            ev.Resolved = true;
            events.Add(SimSoundEvent.PeriodEvent);
        }
        _ = rng;
    }

    private static void PlaceInHallway(GameState state, RoomSide side, IReadOnlyList<WorldRect> colliders)
    {
        var list = state.Students.Where(s => s.RoomSide == side).ToList();
        var desks = state.Classrooms[side].Furniture.Where(f => f.Type == FurnitureType.Desk).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var student = list[i];
            var assignedDesk = desks.FirstOrDefault(d => d.AssignedStudentId == student.Id) ?? (i < desks.Count ? desks[i] : null);
            student.DeskId = assignedDesk?.Id;
            student.Seated = false;
            ClearSeat(student);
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
            (student.WorldX, student.WorldY) = WorldCollision.NearestFree(Constants.Hallway.CenterX + colOffset, 4.4f + i * 1.15f, colliders);
            if (assignedDesk != null)
            {
                var w = Constants.LocalToWorld(side, assignedDesk.X, assignedDesk.Y);
                var seat = WorldGeometry.Seat(w.X, w.Y, assignedDesk.Facing);
                (student.TargetX, student.TargetY) = (seat.StandX, seat.StandWorldY);
                if (WorldCollision.FeetBlocked(student.TargetX, student.TargetY, colliders))
                {
                    // The chair side is walled in by other furniture; walk up from any open side instead.
                    var open = new[] { Direction.S, Direction.E, Direction.W, Direction.N }
                        .Select(f => WorldGeometry.Seat(w.X, w.Y, f))
                        .FirstOrDefault(s => !WorldCollision.FeetBlocked(s.StandX, s.StandWorldY, colliders), seat);
                    (student.TargetX, student.TargetY) = (open.StandX, open.StandWorldY);
                }
            }
            else
            {
                var origin = Constants.RoomOrigins[side];
                student.TargetX = origin.X + 3.5f;
                student.TargetY = origin.Y + 3.5f;
            }
        }
    }

    /// <summary>Seconds for the 4-frame sit-down or stand-up.</summary>
    public const float SitSeconds = 0.5f;

    private static void ClearSeat(StudentState student)
    {
        student.SeatBlend = 0;
        student.SeatDeskId = null;
    }

    private static void BeginSitting(StudentState student, FurnitureItem desk)
    {
        var w = Constants.LocalToWorld(student.RoomSide, desk.X, desk.Y);
        var seat = WorldGeometry.Seat(w.X, w.Y, desk.Facing);
        student.SeatDeskId = desk.Id;
        student.SeatFacing = desk.Facing;
        student.Facing = desk.Facing;
        student.SeatX = seat.SeatX;
        student.SeatY = seat.SeatWorldY;
        student.StandX = student.WorldX;
        student.StandY = student.WorldY;
        student.SeatBlend = 0;
    }

    private static float SeatEase(float t) => t * t * (3 - 2 * t);

    private static void PlaceOnSeatPath(StudentState student)
    {
        var t = SeatEase(student.SeatBlend);
        student.WorldX = student.StandX + (student.SeatX - student.StandX) * t;
        student.WorldY = student.StandY + (student.SeatY - student.StandY) * t;
        student.Facing = student.SeatFacing;
    }

    private static void StepSitDown(StudentState student, float dt)
    {
        if (student.SeatDeskId == null || student.SeatBlend >= 1) return;
        student.SeatBlend = Math.Min(1, student.SeatBlend + dt / SitSeconds);
        PlaceOnSeatPath(student);
    }

    /// <summary>Plays the stand-up before an unseated student walks off. True while it is still playing.</summary>
    private static bool StepStandUp(StudentState student, float dt)
    {
        if (student.Seated || student.SeatDeskId == null) return false;
        student.SeatBlend = Math.Max(0, student.SeatBlend - dt / SitSeconds);
        PlaceOnSeatPath(student);
        if (student.SeatBlend > 0) return true;
        student.SeatDeskId = null;
        return false;
    }

    private static void MoveStudentToward(StudentState student, float destX, float destY, float speed, float dt, IReadOnlyList<WorldRect> colliders)
    {
        var dx = destX - student.WorldX;
        var dy = destY - student.WorldY;
        var dist = Hypot(dx, dy);
        if (dist < 0.0001f) return;
        var step = Math.Min(dist, speed * dt);
        (student.WorldX, student.WorldY) = WorldCollision.Move(student.WorldX, student.WorldY, dx / dist * step, dy / dist * step, colliders);
        student.WalkPhase += dt * 10;
        student.Facing = Math.Abs(dx) >= Math.Abs(dy) ? (dx > 0 ? Direction.E : Direction.W) : (dy > 0 ? Direction.S : Direction.N);
    }

    private static bool Anchored(StudentState student) => student.Seated || student.SeatDeskId != null;

    private static void SeparateWalkingStudents(List<StudentState> students, IReadOnlyList<WorldRect> colliders)
    {
        const float minDist = 1.02f;
        for (var i = 0; i < students.Count; i++)
        {
            var a = students[i];
            if (Anchored(a)) continue;
            for (var j = i + 1; j < students.Count; j++)
            {
                var b = students[j];
                if (Anchored(b)) continue;
                var dx = b.WorldX - a.WorldX;
                var dy = b.WorldY - a.WorldY;
                var dist = Hypot(dx, dy);
                if (dist >= minDist) continue;
                var nx = dist < 0.001f ? (i % 2 == 0 ? 1 : -1) : dx / dist;
                var ny = dist < 0.001f ? 0 : dy / dist;
                var push = (minDist - Math.Max(dist, 0.001f)) / 2;
                (a.WorldX, a.WorldY) = WorldCollision.Move(a.WorldX, a.WorldY, -nx * push, -ny * push, colliders);
                (b.WorldX, b.WorldY) = WorldCollision.Move(b.WorldX, b.WorldY, nx * push, ny * push, colliders);
            }
            (a.WorldX, a.WorldY) = WorldCollision.NearestFree(a.WorldX, a.WorldY, colliders);
        }
    }

    /// <summary>
    /// Walks a student along the grid path to their target, around furniture
    /// and through doorways. True once they stand on the target, or as close
    /// to it as the footprints allow.
    /// </summary>
    private static bool WalkStudentToRoomTarget(StudentState student, float dt, bool[,] nav, IReadOnlyList<WorldRect> colliders)
    {
        const float speed = 3.85f;
        var waypoint = WorldCollision.NextWaypoint(nav, student.WorldX, student.WorldY, student.TargetX, student.TargetY);
        var beforeX = student.WorldX;
        var beforeY = student.WorldY;
        MoveStudentToward(student, waypoint.X, waypoint.Y, speed, dt, colliders);
        var remaining = Hypot(student.TargetX - student.WorldX, student.TargetY - student.WorldY);
        if (remaining <= 0.05f)
        {
            student.WorldX = student.TargetX;
            student.WorldY = student.TargetY;
            return true;
        }
        var progress = Hypot(student.WorldX - beforeX, student.WorldY - beforeY);
        // Blocked short of the target (its tile taken by furniture): settle where the footprints allow.
        return progress < speed * dt * 0.05f && remaining < 2.5f;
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
