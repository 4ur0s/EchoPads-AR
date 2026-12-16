using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EchoPads
{
    internal enum ShellScreen { Title, Guide, Settings, Playing, Paused, Result }

    public sealed partial class GameHud
    {
        private static readonly Color Surface = new Color32(14, 22, 37, 255);
        private static readonly Color SecondaryButton = new Color32(37, 53, 73, 255);
        private static readonly Color AccentInk = new Color32(7, 23, 30, 255);
        private static readonly Color ResultInk = new Color32(255, 158, 171, 255);

        private readonly Image[] previewPads = new Image[SequenceGame.PadCount];
        private GameObject menuRoot, titlePage, guidePage, settingsPage, pausePage, resultPage;
        private Text titleRecord, soundValue, resultScore, resultRecord;
        private Button pauseRestart;
        private ShellScreen menuScreen;

        internal void BuildMenu(bool mobile, UnityAction play, UnityAction guide, UnityAction settings,
            UnityAction home, UnityAction resume, UnityAction restart, UnityAction toggleSound)
        {
            var root = Rect("Menu overlay", safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            menuRoot = root.gameObject;
            var shade = Image(root, new Color32(7, 12, 22, 221));
            shade.raycastTarget = true;

            var title = MenuCard(root, "Main menu", 554);
            titlePage = title.gameObject;
            MenuText(title, "Mode", mobile ? "ИГРА В ДОПОЛНЕННОЙ РЕАЛЬНОСТИ" : "ДЕМО ДЛЯ ПК", 17, 24, 13, Accent, true);
            MenuText(title, "Title", "ECHO PADS", 49, 56, 47, Ink, true);
            BuildPreview(title);
            titleRecord = MenuText(title, "Personal best", "", 261, 30, 16, Accent, true);
            MenuText(title, "Game rules summary", "Запомни сигналы и повтори порядок.", 304, 43, 17, Ink);
            MenuButton(title, "Play", "Играть", 372, play, true);
            MenuButton(title, "Instructions", "Как играть", 432, guide);
            MenuButton(title, "Settings", "Настройки", 492, settings);

            var help = MenuCard(root, "Instructions", 446);
            guidePage = help.gameObject;
            MenuText(help, "Title", "Как играть", 27, 46, 34, Ink, true);
            MenuText(help, "First step", mobile ?
                "1. Наведи камеру на стол. Когда появится голубая рамка, нажми «Поставить здесь»." :
                "1. Нажми «Играть», затем «Начать».", 90, 75, 17, Ink);
            MenuText(help, "Second step", "2. Запомни порядок, в котором загораются пэды.", 176, 58, 17, Ink);
            MenuText(help, "Third step", mobile ?
                "3. Повтори порядок касаниями. Каждый раунд добавляет один сигнал." :
                "3. Повтори порядок мышью. Каждый раунд добавляет один сигнал.", 248, 75, 17, Ink);
            MenuButton(help, "Back", "Назад", 375, home);

            var options = MenuCard(root, "Settings", 306);
            settingsPage = options.gameObject;
            MenuText(options, "Title", "Настройки", 25, 46, 34, Ink, true);
            MenuText(options, "Sound hint", "Звук пэдов и ошибки", 82, 34, 17, Muted);
            MenuButton(options, "Toggle sound", "", 139, toggleSound, false, out soundValue);
            MenuButton(options, "Back", "Назад", 235, home);

            var pause = MenuCard(root, "Paused", 332);
            pausePage = pause.gameObject;
            MenuText(pause, "Title", "Пауза", 24, 48, 36, Ink, true);
            MenuButton(pause, "Resume", "Продолжить", 116, resume, true);
            pauseRestart = MenuButton(pause, "Restart", "Начать заново", 176, restart);
            MenuButton(pause, "Home", "Главное меню", 236, home);

            var result = MenuCard(root, "Results", 362);
            resultPage = result.gameObject;
            MenuText(result, "Game over", "Попытка завершена", 26, 48, 28, ResultInk, true);
            resultScore = MenuText(result, "Rounds completed", "", 88, 50, 24, Ink, true);
            resultRecord = MenuText(result, "Personal best", "", 140, 30, 16, Accent, true);
            MenuButton(result, "Retry", "Ещё раз", 219, restart, true);
            MenuButton(result, "Home", "Главное меню", 279, home);
        }

        internal void ShowScreen(ShellScreen next, int best, bool soundOn, bool restartAvailable, int score)
        {
            menuScreen = next;
            bool inGame = next == ShellScreen.Playing;
            gameHeader.SetActive(inGame);
            gameFeedback.SetActive(inGame);
            if (!inGame)
                placementReticle.SetActive(false);
            menuRoot.SetActive(!inGame);
            titlePage.SetActive(next == ShellScreen.Title);
            guidePage.SetActive(next == ShellScreen.Guide);
            settingsPage.SetActive(next == ShellScreen.Settings);
            pausePage.SetActive(next == ShellScreen.Paused);
            resultPage.SetActive(next == ShellScreen.Result);
            titleRecord.text = $"РЕКОРД  {best:00}";
            soundValue.text = soundOn ? "Звук включён" : "Звук выключен";
            pauseRestart.interactable = restartAvailable;
            resultScore.text = $"Пройдено раундов  {score}";
            resultRecord.text = $"РЕКОРД  {best:00}";
        }

        private void AnimatePreview()
        {
            if (menuScreen != ShellScreen.Title)
                return;

            float cycle = Time.unscaledTime * 1.65f;
            int active = Mathf.FloorToInt(cycle) % previewPads.Length;
            float fade = 1f - Mathf.SmoothStep(0.15f, 1f, cycle % 1f);
            for (int i = 0; i < previewPads.Length; i++)
                previewPads[i].color = Color.Lerp(SecondaryButton, PadBoard.Tint(i), i == active ? 0.38f + fade * 0.6f : 0.33f);
        }

        private void BuildPreview(RectTransform card)
        {
            var tray = Rect("Pad preview", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-68, -248), new Vector2(68, -112));
            Image(tray, new Color32(21, 34, 52, 255));
            for (int i = 0; i < previewPads.Length; i++)
            {
                float x = 9 + i % 2 * 61;
                float y = -9 - i / 2 * 61;
                var pad = Rect("Preview pad " + (i + 1), tray, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(x, y - 57), new Vector2(x + 57, y));
                previewPads[i] = Image(pad, PadBoard.Tint(i));
                for (int mark = 0; mark <= i; mark++)
                {
                    float markX = (mark - i * 0.5f) * 9;
                    var dot = Rect("Index mark", pad, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(markX - 2, -2), new Vector2(markX + 3, 3));
                    Image(dot, AccentInk);
                }
            }
        }

        private static RectTransform MenuCard(Transform parent, string name, float height)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var card = Rect(name, parent, middle, middle, new Vector2(-180, -height / 2), new Vector2(180, height / 2));
            Image(card, Surface);
            var cap = Rect("Accent", card, new Vector2(0, 1), Vector2.one, Vector2.down * 3, Vector2.zero);
            Image(cap, Accent);
            return card;
        }

        private Text MenuText(RectTransform panel, string name, string value, float y, float height, int size, Color color,
            bool bold = false) => Label(panel, name, value, size, color, TextAnchor.MiddleCenter,
            new Vector2(21, -y - height), new Vector2(-21, -y), bold);

        private Button MenuButton(RectTransform panel, string name, string text, float y, UnityAction action,
            bool primary = false) => MenuButton(panel, name, text, y, action, primary, out _);

        private Button MenuButton(RectTransform panel, string name, string text, float y, UnityAction action, bool primary,
            out Text label) => MakeButton(panel, name, text, primary ? Accent : SecondaryButton,
            primary ? AccentInk : Ink, action, new Vector2(0, 1), Vector2.one,
            new Vector2(24, -y - 48), new Vector2(-24, -y), out label);
    }
}
