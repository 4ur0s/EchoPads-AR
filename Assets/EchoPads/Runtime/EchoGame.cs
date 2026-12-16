using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EchoPads
{
    [RequireComponent(typeof(PadAudio), typeof(GameHud))]
    public sealed class EchoGame : MonoBehaviour
    {
        private const string RecordKey = "EchoPads.BestRound.v1";
        private const string SoundKey = "EchoPads.SoundEnabled.v1";
        [SerializeField] private Shader boardShader;
        [SerializeField] private Camera desktopCamera;
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARSession arSession;
        [SerializeField] private ARPlaneManager planes;
        [SerializeField] private ARRaycastManager raycasts;
        [SerializeField] private ARAnchorManager anchors;

        private SequenceGame game;
        private PadBoard board;
        private GameHud hud;
        private PadAudio notes;
        private ARAnchor anchor;
        private Coroutine roundRoutine;
        private ShellScreen screen;
        private bool soundOn;
        private bool mobile, placed, trackingInterrupted;
        private int record;
        private string placementError;
        private ArPlacementGuide placementGuide;
        private PlacementStatus placementStatus;
        private bool HasTracking => ARSession.state == ARSessionState.SessionTracking &&
            anchor && anchor.trackingState == TrackingState.Tracking;

        private void Start()
        {
            Application.targetFrameRate = 60;
            mobile = Application.platform == RuntimePlatform.Android;
            desktopCamera.gameObject.SetActive(true);
            arSession.gameObject.SetActive(false);
            planes.gameObject.SetActive(false);
            notes = GetComponent<PadAudio>();
            hud = GetComponent<GameHud>();
            hud.Initialize(StartRun, Relocate, PauseGame, PlaceAtCenter, mobile);
            hud.BuildMenu(mobile, EnterGame, () => SetScreen(ShellScreen.Guide),
                () => SetScreen(ShellScreen.Settings), ReturnToTitle, ResumeGame, RestartRun, ToggleSound);
            record = Mathf.Max(0, PlayerPrefs.GetInt(RecordKey));
            soundOn = PlayerPrefs.GetInt(SoundKey, 1) != 0;
            notes.SetMuted(!soundOn);
            game = NewGame();

            var boardObject = new GameObject("Echo Pads board");
            boardObject.transform.SetParent(transform, false);
            board = boardObject.AddComponent<PadBoard>();
            board.Initialize(boardShader);
            if (mobile)
                placementGuide = new ArPlacementGuide(transform, boardShader, arCamera, planes, raycasts);
            boardObject.SetActive(false);
            SetScreen(ShellScreen.Title);
        }

        private static SequenceGame NewGame() => new(() => Random.Range(0, SequenceGame.PadCount));

        private void SetScreen(ShellScreen next)
        {
            screen = next;
            hud.ShowScreen(next, record, soundOn, placed, game.CompletedRounds);
            if (next == ShellScreen.Playing)
                RefreshHud();
        }

        private void EnterGame()
        {
            if (mobile)
            {
                desktopCamera.gameObject.SetActive(false);
                planes.gameObject.SetActive(true);
                arSession.gameObject.SetActive(true);
            }
            else
            {
                placed = true;
                board.gameObject.SetActive(true);
            }

            SetScreen(ShellScreen.Playing);
        }

        private void ReturnToTitle()
        {
            StopRound();
            ResetPlacement();
            if (mobile)
            {
                arSession.gameObject.SetActive(false);
                planes.gameObject.SetActive(false);
                desktopCamera.gameObject.SetActive(true);
            }
            SetScreen(ShellScreen.Title);
        }

        private void ToggleSound()
        {
            soundOn = !soundOn;
            notes.SetMuted(!soundOn);
            PlayerPrefs.SetInt(SoundKey, soundOn ? 1 : 0);
            PlayerPrefs.Save();
            SetScreen(ShellScreen.Settings);
        }

        private void PauseGame()
        {
            if (screen != ShellScreen.Playing)
                return;

            StopRound();
            placementGuide?.Hide();
            SetScreen(ShellScreen.Paused);
        }

        private void ResumeGame()
        {
            SetScreen(ShellScreen.Playing);
            if (mobile && placed && !HasTracking)
            {
                trackingInterrupted = true;
                return;
            }

            if (game.Phase == GamePhase.RoundComplete)
                game.NextRound();
            if (trackingInterrupted)
            {
                trackingInterrupted = false;
                game.Replay();
            }
            if (game.Phase == GamePhase.Playback)
                QueuePlayback(0.3f);
        }

        private void RestartRun()
        {
            StopRound();
            trackingInterrupted = false;
            game = NewGame();
            if (mobile && placed && !anchor)
                ResetPlacement();

            SetScreen(ShellScreen.Playing);
            StartRun();
        }

        private void OnApplicationPause(bool suspended)
        {
            if (suspended && mobile)
                PauseGame();
        }

        private bool ProcessBack()
        {
            if (Keyboard.current is not { } keyboard || !keyboard.escapeKey.wasPressedThisFrame)
                return false;

            switch (screen)
            {
                case ShellScreen.Title:
                    if (mobile)
                        Application.Quit();
                    break;
                case ShellScreen.Playing:
                    PauseGame();
                    break;
                case ShellScreen.Paused:
                    ResumeGame();
                    break;
                default:
                    ReturnToTitle();
                    break;
            }
            return true;
        }

        private void Update()
        {
            if (ProcessBack() || screen != ShellScreen.Playing)
                return;

            if (mobile)
            {
                if (placed && !anchor)
                {
                    Relocate();
                    placementError = "Точка привязки потеряна. Выберите место ещё раз.";
                    RefreshHud();
                }

                if (placed && !HasTracking)
                {
                    if (!trackingInterrupted)
                    {
                        trackingInterrupted = true;
                        StopRound();
                    }
                    RefreshHud();
                    return;
                }

                if (placed)
                    SyncBoardToAnchor();

                if (trackingInterrupted)
                {
                    trackingInterrupted = false;
                    if (game.Phase == GamePhase.RoundComplete)
                        game.NextRound();
                    if (game.Replay())
                        QueuePlayback(0.3f);
                    else
                        RefreshHud();
                }

                if (!placed)
                {
                    var next = placementGuide.Update();
                    if (next != placementStatus)
                    {
                        placementStatus = next;
                        placementError = null;
                        RefreshHud();
                    }
                }
            }
            else if (Keyboard.current is { } keyboard)
            {
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                    StartRun();
                if (keyboard.digit1Key.wasPressedThisFrame) PressPad(0);
                if (keyboard.digit2Key.wasPressedThisFrame) PressPad(1);
                if (keyboard.digit3Key.wasPressedThisFrame) PressPad(2);
                if (keyboard.digit4Key.wasPressedThisFrame) PressPad(3);
            }

            if (TryGetPointer(out var position) && !hud.BlocksPointer(position))
            {
                if (!placed)
                    Place(position);
                else if (game.Phase == GamePhase.Input)
                {
                    if (mobile)
                        Physics.SyncTransforms();
                    PressPad(board.Pick((mobile ? arCamera : desktopCamera).ScreenPointToRay(position)));
                }
            }
        }

        private bool TryGetPointer(out Vector2 position)
        {
            if (mobile && Touchscreen.current is { } touchscreen)
            {
                var touch = touchscreen.primaryTouch;
                position = touch.position.ReadValue();
                return touch.press.wasPressedThisFrame;
            }

            if (!mobile && Mouse.current is { } mouse)
            {
                position = mouse.position.ReadValue();
                return mouse.leftButton.wasPressedThisFrame;
            }

            position = default;
            return false;
        }

        private void PlaceAtCenter() => Place(placementGuide.ScreenCenter);

        private void Place(Vector2 screenPosition)
        {
            if (!mobile || placed || screen != ShellScreen.Playing ||
                !placementGuide.FindSurface(screenPosition, out var plane, out var pose, out bool fits))
                return;

            if (!fits)
            {
                placementError = "Здесь поле выйдет за край. Выберите место ближе к середине стола.";
                RefreshHud();
                return;
            }

            anchor = anchors.AttachAnchor(plane, pose);
            if (!anchor)
            {
                placementError = "Не удалось закрепить поле. Попробуйте ещё раз.";
                RefreshHud();
                return;
            }

            placementError = null;
            placed = true;
            placementGuide.Hide();
            SyncBoardToAnchor();
            board.transform.localScale = Vector3.one * ArPlacementGuide.Scale;
            board.gameObject.SetActive(true);
            RefreshHud();
        }

        private void OnDestroy() => placementGuide?.Dispose();

        private void SyncBoardToAnchor()
        {
            var origin = anchor.transform;
            board.transform.SetPositionAndRotation(origin.TransformPoint(Vector3.up * 0.003f), origin.rotation);
        }

        private void Relocate()
        {
            if (!mobile)
                return;

            StopRound();
            ResetPlacement();
            RefreshHud();
        }

        private void ResetPlacement()
        {
            board.gameObject.SetActive(false);
            placementGuide?.Hide();
            placementStatus = PlacementStatus.Scanning;
            if (anchor)
                Destroy(anchor.gameObject);
            anchor = null;
            placed = false;
            trackingInterrupted = false;
            placementError = null;
            game = NewGame();
        }

        private void StartRun()
        {
            if (!placed || (mobile && !HasTracking) ||
                (game.Phase != GamePhase.Ready && game.Phase != GamePhase.Failed))
                return;

            game.Start();
            board.ResetFeedback();
            QueuePlayback(0.45f);
        }

        private void QueuePlayback(float delay)
        {
            RefreshHud();
            roundRoutine = StartCoroutine(PlayPattern(delay));
        }

        private IEnumerator PlayPattern(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            float interval = Mathf.Max(0.38f, 0.72f - (game.Pattern.Count - 1) * 0.035f);
            foreach (int pad in game.Pattern)
            {
                board.Pulse(pad, interval * 0.60f);
                notes.Play(pad);
                yield return new WaitForSecondsRealtime(interval);
            }

            game.BeginInput();
            roundRoutine = null;
            RefreshHud();
        }

        private void PressPad(int pad)
        {
            if (pad < 0)
                return;

            switch (game.Press(pad))
            {
                case PadResult.Ignored:
                    return;
                case PadResult.Mistake:
                    board.ShowMistake(pad);
                    notes.PlayMistake();
                    SetScreen(ShellScreen.Result);
                    return;
                case PadResult.Match:
                    board.Pulse(pad, 0.15f);
                    notes.Play(pad);
                    break;
                case PadResult.RoundComplete:
                    board.Pulse(pad, 0.15f);
                    notes.Play(pad);
                    if (game.CompletedRounds > record)
                    {
                        record = game.CompletedRounds;
                        PlayerPrefs.SetInt(RecordKey, record);
                        PlayerPrefs.Save();
                    }
                    roundRoutine = StartCoroutine(AdvanceAfterFeedback());
                    break;
            }

            RefreshHud();
        }

        private IEnumerator AdvanceAfterFeedback()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            game.NextRound();
            yield return PlayPattern(0.35f);
        }

        private void StopRound()
        {
            if (roundRoutine != null)
                StopCoroutine(roundRoutine);
            roundRoutine = null;
            notes.Stop();
            board.ResetFeedback();
        }

        private void RefreshHud()
        {
            if (!placed)
            {
                var (title, detail) = placementStatus switch
                {
                    PlacementStatus.Ready => ("Место подходит", "Нажмите «Поставить здесь» или коснитесь стола в кадре."),
                    PlacementStatus.TooNearEdge => ("Не хватает места", "Сместите рамку ближе к середине стола."),
                    PlacementStatus.AimAtSurface => ("Поверхность найдена", "Наведите центр экрана на свободное место на столе."),
                    PlacementStatus.Unsupported => ("AR недоступна", "Проверьте поддержку ARCore и сервисы Google Play для AR."),
                    _ => ("Ищем поверхность", "Медленно наведите камеру на хорошо освещённый стол.")
                };
                hud.Render(title, placementError ?? detail, 0, record, 0, placement: placementStatus);
                return;
            }

            int round = game.Pattern.Count;
            if (mobile && !HasTracking)
            {
                hud.Render("Восстанавливаем привязку", "Наведите камеру на место, где стояло поле.", round, record, 0);
                return;
            }

            switch (game.Phase)
            {
                case GamePhase.Ready:
                    hud.Render("Готовы повторить ритм?", mobile ? "Пэды загорятся по очереди. Запомните порядок." :
                        "Запомните порядок и повторите мышью или клавишами 1–4.",
                        0, record, 0, "Начать", mobile);
                    break;
                case GamePhase.Playback:
                    hud.Render("Запоминайте", "Смотрите, в каком порядке загораются пэды.", round, record, 0);
                    break;
                case GamePhase.Input:
                    hud.Render("Ваш ход", $"Повторите порядок  ·  {game.MatchedCount} из {round}",
                        round, record, (float)game.MatchedCount / round);
                    break;
                case GamePhase.RoundComplete:
                    hud.Render("Верно", "В следующем раунде добавится один сигнал.", round, record, 1);
                    break;
            }
        }

    }
}
