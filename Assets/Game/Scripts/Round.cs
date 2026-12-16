using UnityEngine;

public class Round : MonoBehaviour
{
    public RoomRig rig;
    public InputMode input;
    public Place place;
    public BoardUI ui;
    public Transform board;
    public Part part;
    public Dial dial;
    public Collider partGrip;
    public Collider dialGrip;
    public Glow partGlow;
    public Glow dialGlow;
    public GameObject socketLight;
    public GameObject[] marks;
    public float missionSeconds = 90f;
    public float grabRange = 0.065f;

    enum Stage
    {
        Menu, Select, Pick, Transition, Place, Play, Result, Loss
    }
    public int Level { get; private set; } = 1;
    TrainingView training;
    ShiftList shifts;
    public int[] PracticeJobs()
    {
        return training.Jobs();
    }
    Radio radio;
    Score music;
    Helmet helmet;
    Guide guide;
    LossView loss;
    CaseClock caseClock;
    ToolKit kit;
    CaseWork work;
    RoomLinks links;
    bool showKitHint;
    int layout;
    bool woreHeadset = true;
    Stage stage;
    bool started;
    bool focused = true;
    bool timed;
    int held = -1;
    int owner;
    int near = -1;
    int nearHand = -1;
    int shownSecond = -1;
    double deadline;
    double pausedAt;
    float tickAfter;
    int Score => (part.Solved ? 1 : 0) + (dial.Solved ? 1 : 0) + work.Extra;

    public void Penalty(float seconds)
    {
        if (stage == Stage.Play && timed)
            deadline -= seconds;
    }

    void Start()
    {
        board.gameObject.SetActive(false);
        place.Hide();
        ui.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!focused || !rig.Head)
            return;
        if (started && UnityEngine.XR.XRSettings.isDeviceActive && OVRManager.instance)
        {
            bool present = OVRManager.instance.isUserPresent && OVRManager.hasInputFocus && rig.Ready;
            if (woreHeadset != present)
            {
                woreHeadset = present;
                PausePlay(!present);
            }
            if (!present)
                return;
        }

        if (!started)
        {
            if (!rig.Ready)
                return;
            if (Application.platform == RuntimePlatform.Android && OVRManager.fixedFoveatedRenderingSupported)
            {
                OVRManager.useDynamicFoveatedRendering = false;
                OVRManager.foveatedRenderingLevel = OVRManager.FoveatedRenderingLevel.Low;
            }
            RoomDepth.StartFor(rig);
            radio = gameObject.AddComponent<Radio>();
            music = Instantiate(Resources.Load<Score>("Music"), transform, false);
            helmet = Instantiate(Resources.Load<GameObject>("Helmet"), rig.Head, false).GetComponent<Helmet>();
            shifts = Instantiate(Resources.Load<ShiftList>("Shifts"), rig.Head, false);
            shifts.gameObject.SetActive(false);
            training = Instantiate(Resources.Load<TrainingView>("Training"), rig.Head, false);
            guide = Instantiate(Resources.Load<GameObject>("Guide"), rig.Head, false).GetComponent<Guide>();
            loss = Instantiate(Resources.Load<GameObject>("LossView"), rig.Head, false).GetComponent<LossView>();
            loss.Hide();
            caseClock = Instantiate(Resources.Load<GameObject>("CaseClock"), board, false).GetComponent<CaseClock>();
            kit = gameObject.AddComponent<ToolKit>();
            kit.Init(this);
            work = Instantiate(Resources.Load<GameObject>("CaseWork"), board, false).GetComponent<CaseWork>();
            work.Init(this, kit);
            links = gameObject.AddComponent<RoomLinks>();
            links.Init(this);
            started = true;
            ui.viewer = rig.Head;
            ui.consoleHints = true;
            ui.gameObject.SetActive(true);
            Menu();
            helmet.Begin();
        }

        input.Read(false);
        var right = input.hands[1];
        var left = input.hands[0];
        if (!timed)
        {
            training.Step(Time.unscaledDeltaTime);
            training.Hover(left, right, Time.unscaledDeltaTime);
        }
        if (stage == Stage.Menu)
        {
            helmet.Hover(right.primaryTouch, right.secondaryTouch);
            if (helmet.MenuReady && radio)
            {
                bool active = false;
                foreach (var hand in input.hands)
                    active |= hand.tracked && (hand.trigger || hand.grip || hand.primary || hand.secondary || hand.stick || hand.axis.sqrMagnitude > .12f);
                radio.Wait(active, Time.unscaledDeltaTime);
            }
            if (helmet.MenuReady && (right.primaryDown || right.secondaryDown))
            {
                if (radio)
                    radio.Stop();
                timed = right.secondaryDown;
                layout = timed ? Random.Range(1, int.MaxValue) : 11;
                stage = Stage.Transition;
                ui.Sound("click");
                helmet.LeaveMenu(timed);
                input.Clear();
            }
            return;
        }
        if (stage == Stage.Transition)
        {
            if (!helmet.Leaving)
            {
                helmet.Field();
                if (timed)
                {
                    shifts.Show();
                    stage = Stage.Select;
                    input.Clear();
                    return;
                }
                PickTraining(true);
            }
            return;
        }
        if (stage == Stage.Pick)
        {
            int choice = training.ReadPick(right, ui);
            if (choice < 0)
                Menu();
            if (choice > 0)
            {
                training.Hide();
                ui.Sound("click");
                place.Begin();
                guide.gameObject.SetActive(true);
                stage = Stage.Place;
                training.Speak(1, radio);
                input.Clear();
                rig.OpenRoom();
            }
            return;
        }
        if (stage == Stage.Select)
        {
            int choice = shifts.Read(right, ui);
            if (choice < 0)
                Menu();
            if (choice > 0)
            {
                Level = choice;
                missionSeconds = ShiftBook.TimeFor(Level);
                shifts.gameObject.SetActive(false);
                ui.Sound("click");
                place.Begin();
                guide.gameObject.SetActive(true);
                stage = Stage.Place;
                input.Clear();
                rig.OpenRoom();
            }
            return;
        }
        if (stage == Stage.Place)
        {
            MarkTable(right, left);
            return;
        }
        input.Draw(false, null);
        if (stage == Stage.Play)
        {
            if (!timed && HandleQuestions(left, right))
                return;
            Play();
            if (!timed && stage == Stage.Play)
                training.Coach(kit, work, radio);
            return;
        }
        if (stage == Stage.Result && radio)
            radio.Result(Time.unscaledDeltaTime);
        ResultInput(right);
    }

    void PickTraining(bool reset)
    {
        stage = Stage.Pick;
        links.ClearLinks();
        kit.ClearKit();
        board.gameObject.SetActive(false);
        guide.gameObject.SetActive(false);
        place.ResetTable();
        place.Hide();
        ui.Standby();
        guide.Progress(-1);
        training.Pick(reset);
        training.Speak(0, radio);
        input.Clear();
    }

    bool HandleQuestions(InputMode.Hand left, InputMode.Hand right)
    {
        if (left.secondaryDown || (training.Asking && right.secondaryDown))
        {
            if (training.Asking)
                training.Hide();
            else
            {
                kit.DismissPack();
                training.OpenQuestions();
                radio.Stop();
            }
            ui.Sound("click");
            input.Clear();
            return true;
        }
        if (!training.Asking)
            return false;
        if (left.primaryDown)
            Menu();
        else
        {
            training.ReadQuestion(right, radio, ui);
            if (!training.Asking)
                input.Clear();
        }
        return true;
    }

    void ResultInput(InputMode.Hand right)
    {
        if (stage == Stage.Loss)
        {
            if (!loss.Ready)
                return;
            loss.Hover(right.primaryTouch, right.secondaryTouch);
        }
        else
        {
            guide.Set(0, "A", timed ? FieldWords.Text.retry : "Другая тренировка", right.primaryTouch);
            guide.Set(2, "R", timed && Level < 10 ? "Следующая смена" : "", right.stickTouch);
            guide.Set(1, "B", FieldWords.Text.menu, right.secondaryTouch);
        }
        if (stage == Stage.Result && timed && Level < 10 && right.stickDown && ShiftBook.Open > Level)
        {
            Level++;
            missionSeconds = ShiftBook.TimeFor(Level);
            layout = Random.Range(1, int.MaxValue);
            BeginRound();
            return;
        }
        if (right.primaryDown)
        {
            if (!timed && stage == Stage.Result)
            {
                PickTraining(false);
                return;
            }
            BeginRound();
        }
        else if (right.secondaryDown)
            Menu();
    }

    void Menu()
    {
        if (stage == Stage.Loss)
            loss.Dismiss();
        caseClock.Silence();
        stage = Stage.Menu;
        if (music)
            music.Silence();
        if (radio)
            radio.Menu();
        if (training)
            training.Hide();
        if (shifts)
            shifts.gameObject.SetActive(false);
        links.ClearLinks();
        kit.ClearKit();
        board.gameObject.SetActive(false);
        place.ResetTable();
        place.Hide();
        guide.gameObject.SetActive(false);
        guide.Progress(-1);
        ui.Standby();
        input.Draw(false, null);
        helmet.ShowMenu();
        input.Clear();
    }

    void MarkTable(InputMode.Hand right, InputMode.Hand left)
    {
        if (right.secondaryDown)
        {
            Menu();
            return;
        }
        if (left.secondaryDown)
        {
            place.Virtual(rig);
            if (!timed)
                training.Speak(place.IsVirtual ? 2 : 1, radio);
            ui.Sound("click");
        }
        else if (left.primaryDown)
            place.Undo();
        else if (right.primaryDown && place.CanTrim)
            place.Trim();
        else if (right.primaryDown && !place.IsVirtual && !rig.SceneAccess)
            rig.RetryAccess();
        else if (right.primaryDown && !place.IsVirtual && !rig.HasRoomMap)
            rig.RequestRoomScan();

        place.UpdatePose(rig, right);
        input.DrawRight(place.Tip);
        if (right.click || place.ConfirmReady)
        {
            bool done = place.Press();
            if (place.TooSmall && radio)
                radio.Small();
            ui.Sound(done ? "snap" : place.Rejected ? "turn" : "click");
            rig.Pulse(false, place.Rejected ? .33f : .13f, .035f);
            if (done)
            {
                board.SetPositionAndRotation(place.Chosen.position, place.Chosen.rotation);
                BeginRound();
                return;
            }
        }
        guide.Caption(place.Prompt, place.Detail);
        guide.Set(0, "RT", place.PickingHeight ? FieldWords.Text.setHeight : FieldWords.Text.select, right.triggerTouch);
        guide.Set(1, "Y", place.IsVirtual ? FieldWords.Text.realTable : FieldWords.Text.virtualTable, left.secondaryTouch);
        guide.Set(2, "X", place.CanUndo ? FieldWords.Text.undo : "", left.primaryTouch);
        guide.Set(3, "B", FieldWords.Text.menu, right.secondaryTouch);
        string extra = place.CanTrim ? FieldWords.Text.trim : "";
        if (!place.IsVirtual && !rig.SceneAccess)
            extra = FieldWords.Text.room;
        else if (!place.IsVirtual && !rig.HasRoomMap)
            extra = FieldWords.Text.scan;
        guide.Set(4, "A", extra, right.primaryTouch);
        guide.Set(5, "R", place.PickingHeight ? FieldWords.Text.distance : "", right.stickTouch);
    }

    void BeginRound()
    {
        if (stage == Stage.Loss)
            loss.Dismiss();
        helmet.Field();
        caseClock.Silence();
        guide.gameObject.SetActive(false);
        input.Draw(false, null);
        place.Hide();
        board.gameObject.SetActive(true);
        kit.ResetKit();
        var savedRandom = Random.state;
        Random.InitState(layout);
        work.ResetWork(timed);
        Random.state = savedRandom;
        links.ResetLinks();
        guide.Progress(0, work.TargetCount);
        ui.targetCount = work.TargetCount;
        guide.Caption(FieldWords.Text.kit, FieldWords.Text.aimDown);
        for (int i = 0; i < guide.binds.Length; i++)
            guide.Set(i, "", "", false);
        showKitHint = true;
        part.ResetPart();
        dial.ResetDial();
        marks[0].SetActive(false);
        marks[1].SetActive(false);
        socketLight.SetActive(false);
        held = -1;
        near = -1;
        nearHand = -1;
        partGlow.Show(false);
        dialGlow.Show(false);
        ui.Hint(null, "");
        ui.Hover(null);
        ui.transform.SetPositionAndRotation(board.TransformPoint(new Vector3(0.13f, 0.080f, -0.088f)), board.rotation * Quaternion.Euler(76f, 0f, 0f));
        stage = Stage.Play;
        deadline = Time.unscaledTimeAsDouble + missionSeconds;
        if (radio)
            radio.Begin(timed, Mathf.CeilToInt(missionSeconds), !timed);
        if (music && timed)
            music.Begin(missionSeconds);
        if (!timed)
            training.StartCase(radio);
        shownSecond = -1;
        UpdateStatus(true);
        input.Clear();
        Debug.Log("Bomb Squad: round started");
    }

    void Play()
    {
        if (timed && Time.unscaledTimeAsDouble >= deadline)
        {
            End(false);
            return;
        }
        kit.Step((held >= 0 && owner == 0) || work.Busy(0) || work.AtGrip(input.hands[0]),
                 (held >= 0 && owner == 1) || work.Busy(1) || work.AtGrip(input.hands[1]));
        if (kit.InventoryOpen)
            showKitHint = false;

        int oldScore = Score;
        work.Step(held >= 0 && owner == 0, held >= 0 && owner == 1, timed);
        links.SetTwist(work.Twist);
        if (work.Broken || (timed && Time.unscaledTimeAsDouble >= deadline))
        {
            End(false);
            return;
        }
        if (Score == work.TargetCount)
        {
            End(true);
            return;
        }
        if (radio && (timed || !training.Speaking))
        {
            int remaining = timed ? Mathf.CeilToInt((float)(deadline - Time.unscaledTimeAsDouble)) : int.MaxValue;
            bool back = radio.CheckBack && work.SeesBack(rig.Head);
            radio.Tick(remaining, Score, work.TargetCount, work.Twist, back, Time.unscaledDeltaTime);
        }
        UpdateStatus(oldScore != Score);
        ui.transform.SetPositionAndRotation(board.TransformPoint(new Vector3(0.13f, 0.080f, -0.088f)), board.rotation * Quaternion.Euler(76f, 0, 0));
        if (held >= 0)
        {
            InputMode.Hand hand = input.hands[owner];
            if (!hand.tracked)
            {
                Drop(false);
                return;
            }
            if (held == 0)
            {
                part.Follow(hand.Palm);
                socketLight.SetActive(part.NearSlot());
            }
            else if (dial.Follow(hand.Palm) && Time.unscaledTime >= tickAfter)
            {
                tickAfter = Time.unscaledTime + 0.065f;
                ui.Sound("turn");
            }
            if (!hand.grip)
                Drop(true);
            return;
        }

        float best = float.PositiveInfinity;
        int bestHand = -1;
        int target = -1;
        for (int i = 0; i < 2; i++)
        {
            InputMode.Hand hand = input.hands[i];
            if (!hand.tracked || kit.Busy(i) || work.Busy(i))
                continue;
            float partGap = float.MaxValue;
            float dialGap = float.MaxValue;
            Vector3 palm = hand.Palm.position;
            if (part.gameObject.activeInHierarchy && work.Open && !part.Solved && !part.Moving)
                partGap = Vector3.Distance(palm, partGrip.ClosestPoint(palm));
            if (dial.gameObject.activeInHierarchy && !dial.Solved)
                dialGap = Vector3.Distance(palm, dialGrip.ClosestPoint(palm));
            if (work.AtFace(hand) && Mathf.Min(partGap, dialGap) > .012f)
                continue;
            float gap = Mathf.Min(partGap, dialGap);
            int hit = partGap <= dialGap ? 0 : 1;
            float range = Mathf.Min(.038f, grabRange);
            if (near == hit && i == nearHand && !hand.grab)
                range += .008f;
            if (gap > range)
                continue;
            if (gap < best || hand.grab)
            {
                best = gap;
                target = hit;
                bestHand = i;
                if (hand.grab)
                    break;
            }
        }
        nearHand = bestHand;
        SetFocus(target);
        if (near == -1)
            ui.Hint(work.Target, work.Prompt);
        if (bestHand < 0 || !input.hands[bestHand].grab)
            return;
        owner = bestHand;
        held = target;
        input.hands[owner].holding = true;
        Transform pose = input.hands[owner].Palm;
        if (held == 0)
            part.Take(pose);
        else
            dial.Take(pose);
        rig.Pulse(owner == 0, 0.13f, 0.035f);
    }

    void LateUpdate()
    {
        if (!started || stage != Stage.Play)
            return;
        bool visible = !kit.InventoryOpen && (timed || !training.Asking);
        if (guide.gameObject.activeSelf != visible)
            guide.gameObject.SetActive(visible);
        if (!visible)
            return;
        guide.Set(1, "Y", timed ? "" : "Задать вопрос", !timed && input.hands[0].secondaryTouch);
        var words = FieldWords.Text;
        bool hasTarget = !string.IsNullOrEmpty(ui.currentHint);
        if (!hasTarget)
        {
            string mode = timed ? words.shift : words.training;
            bool carry = kit.Carrying(1);
            bool first = showKitHint && !carry;
            guide.Caption(first ? words.kit : mode, first ? words.aimDown : Score + " / " + work.TargetCount);
            string action = carry ? words.putDown : words.kit;
            guide.Set(0, "RG", first ? words.hold : action, input.hands[1].gripHint);
            return;
        }
        guide.Caption(ui.currentHint, "");
        int side = near >= 0 ? nearHand : work.HintSide;
        if (side < 0)
        {
            bool needsKit = ui.currentHint == words.driver;
            guide.Set(0, "RG", needsKit ? words.kit : "", needsKit && input.hands[1].gripHint);
            return;
        }
        bool trigger = near < 0 && work.HintTrigger;
        var hand = input.hands[side];
        string key = trigger ? (side == 0 ? "LT" : "RT") : (side == 0 ? "LG" : "RG");
        guide.Set(0, key, trigger ? words.trigger : words.hold, trigger ? hand.triggerTouch : hand.gripHint);
    }

    void SetFocus(int target)
    {
        if (target == near)
            return;
        near = target;
        partGlow.Show(target == 0);
        dialGlow.Show(target == 1);
        if (target == 0)
            ui.Hint(part.transform, ui.partHint);
        else if (target == 1)
            ui.Hint(dial.transform, ui.dialHint);
        else
            ui.Hint(null, "");
        if (target >= 0)
            ui.Sound("hover");
    }

    void Drop(bool check)
    {
        if (held < 0)
            return;
        int released = held;
        held = -1;
        input.hands[owner].holding = false;
        socketLight.SetActive(false);
        bool solved = false;
        if (released == 0)
            solved = part.Release(check);
        else if (check)
            solved = dial.Release();
        SetFocus(-1);
        if (!solved)
            return;
        marks[released].SetActive(true);
        rig.Pulse(owner == 0, 0.32f, 0.08f);
        ui.Sound("snap");
        UpdateStatus(true);
        if (Score == work.TargetCount)
            End(true);
    }

    void UpdateStatus(bool force)
    {
        double remaining = deadline - Time.unscaledTimeAsDouble;
        if (timed)
        {
            caseClock.Count(remaining);
            if (music)
                music.Count(remaining, radio && radio.Speaking);
        }
        else if (shownSecond < 0)
            caseClock.Set(-1, false);
        int seconds = Mathf.Max(0, Mathf.CeilToInt((float)remaining));
        if (!force && (!timed || shownSecond == seconds))
            return;
        shownSecond = seconds;
        if (!ui.consoleHints)
            ui.Status(Score, seconds, false);
        guide.Progress(Score, work.TargetCount);
    }

    void End(bool won)
    {
        if (stage != Stage.Play)
            return;
        stage = won ? Stage.Result : Stage.Loss;
        int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.unscaledTimeAsDouble)));
        if (won && timed)
            caseClock.Set(seconds, false);
        if (!timed)
            training.Hide();
        if (radio)
            radio.Finish(timed, won, seconds);
        if (music && timed)
            music.Finish();
        var impact = new Pose(board.position, board.rotation);
        caseClock.Silence();
        kit.ReleaseHands();
        work.Release();
        Drop(false);
        SetFocus(-1);
        ui.Hint(null, "");
        ui.transform.SetPositionAndRotation(board.TransformPoint(new Vector3(0f, 0.198f, 0.122f)), board.rotation * Quaternion.Euler(14f, 0f, 0f));
        ui.Standby();
        guide.Progress(-1);
        input.Clear();
        Debug.Log("Bomb Squad: result " + Score);
        if (!won)
        {
            helmet.Hide();
            board.SetPositionAndRotation(impact.position, impact.rotation);
            if (timed && !work.Broken)
                caseClock.Set(0, false);
            guide.gameObject.SetActive(false);
            loss.Begin(board.TransformPoint(new Vector3(0, .13f, 0)), Score, work.TargetCount);
            caseClock.Blast();
            rig.Pulse(true, .3f, .09f);
            rig.Pulse(false, .3f, .09f);
            return;
        }
        guide.gameObject.SetActive(true);
        if (timed && ShiftBook.Win(Level) && radio)
            radio.Milestone(Level == 10);
        string outcome = timed ? ui.winText : ui.trainedText;
        guide.Caption(outcome, Score + " " + ui.scoreWord + " " + work.TargetCount);
        for (int i = 2; i < guide.binds.Length; i++)
            guide.Set(i, "", "", false);
        guide.Set(0, "A", FieldWords.Text.retry, false);
        guide.Set(1, "B", FieldWords.Text.menu, false);
        caseClock.shutdown.Play();
    }

    void OnApplicationFocus(bool active)
    {
        if (active == focused)
            return;
        focused = active;
        if (!started)
            return;
        PausePlay(!active || !woreHeadset);
    }

    bool paused;
    void PausePlay(bool stop)
    {
        if (paused == stop)
            return;
        paused = stop;
        if (radio)
            radio.Pause(stop);
        if (music)
            music.Pause(stop);
        caseClock.PauseAudio(stop);
        loss.Pause(stop);
        if (stop)
        {
            pausedAt = Time.unscaledTimeAsDouble;
            kit.ReleaseHands();
            work.Release();
            Drop(false);
            SetFocus(-1);
            return;
        }
        if (stage == Stage.Play)
            deadline += Time.unscaledTimeAsDouble - pausedAt;
        input.Clear();
    }
}
