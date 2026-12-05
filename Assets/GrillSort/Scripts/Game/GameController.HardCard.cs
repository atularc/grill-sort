using System.Collections;
using UnityEngine;

namespace GrillSort
{
    /// <summary>
    /// Hard-level start card (user 2026-12-05). Sort Streak opens a Hard level with a band and a social-proof line
    /// ("59.69% fail here. Try your best!"), which makes the level feel like a challenge worth taking, not a warning.
    /// Ours: a grill-red band with a flame badge, the challenge name (never "Hard" / "Very Hard"), a white card with a
    /// "% of players" line, then "Good luck!" floats up in a calm voice. The numbers sit inside the tier's target pass
    /// band from iKame's curve (Hard 35-50%, Very Hard 15-30%, shown a little kinder); swap in real pass rates from
    /// analytics once they exist.
    /// </summary>
    public sealed partial class GameController
    {
        Coroutine _hardCo;

        // every line is two short rows with a hand-placed break, so no word is ever left alone on a row
        static readonly string[] HardLines =
        {
            "Only {p} of chefs serve every order here.\nWill you?",
            "{f} of players get stuck on this grill.\nCan you beat it?",
            "Just {p} of chefs clear this level.\nJoin them!",
            "This grill beat {f} of players.\nShow it who's the chef!",
            "Only {p} reach the last order.\nYour turn!",
            "{f} couldn't finish this one.\nProve them wrong!",
        };

        void ShowHardCard()
        {
            if (ui.hardCard == null) return;
            if (_hardCo != null) { StopCoroutine(_hardCo); _hardCo = null; }
            ui.hardCard.alpha = 0f;
            if (ui.hardGoodLuck != null) ui.hardGoodLuck.gameObject.SetActive(false);
            if (_level == null || !_level.hard || _autoPlay) return;
            bool master = _level.tier == "Very Hard" || _level.tier == "Super Hard";
            ui.hardTitle.text = master ? "Master Chef Challenge" : "Chef's Challenge";
            // a steady number per level, with one decimal so it reads as measured
            uint h = (uint)_levelNumber * 2654435761u;
            float u01 = (h >> 8) % 1000 / 1000f;
            float fail = master ? Mathf.Lerp(61f, 72f, u01) : Mathf.Lerp(50f, 60f, u01);
            string Pct(float v) => "<color=#EE6A12>" + v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%</color>";
            string line = HardLines[(_levelNumber / 5) % HardLines.Length];
            ui.hardLine.text = line.Replace("{p}", Pct(100f - fail)).Replace("{f}", Pct(fail));
            _hardCo = StartCoroutine(HardCardAnim());
        }

        IEnumerator HardCardAnim()
        {
            while (Covered) yield return null;
            yield return new WaitForSeconds(.35f);
            int level = _levelNumber;
            var band = ui.hardBand; var badge = ui.hardBadge; var panel = ui.hardPanel;
            ui.hardCard.alpha = 1f;
            badge.localScale = Vector3.zero; panel.localScale = new Vector3(.85f, .85f, 1f);
            var lineGroup = ui.hardLine; lineGroup.alpha = 0f; panel.GetComponent<UnityEngine.UI.Image>().color = new Color(1, 1, 1, 0);
            audioManager.Play(art.whoosh, .35f, 1.05f);
            yield return Tween.Run(.32f, t => band.anchoredPosition = new Vector2(Mathf.Lerp(-1500f, 0f, Ease.OutCubic(t)), band.anchoredPosition.y));
            StartCoroutine(Tween.Scale(badge, Vector3.one, .3f, t => Ease.OutBack(t, 2f)));
            var panelImg = panel.GetComponent<UnityEngine.UI.Image>();
            yield return Tween.Run(.25f, t =>
            {
                float k = Mathf.Lerp(.85f, 1f, Ease.OutBack(t));
                panel.localScale = new Vector3(k, k, 1f);
                panelImg.color = new Color(1, 1, 1, t); lineGroup.alpha = t;
            });
            // hold while the player reads; any touch or move sends it away early
            float hold = 2.6f, start = Time.unscaledTime;
            while (Time.unscaledTime - start < hold && level == _levelNumber && !PointerPressed()) yield return null;
            yield return Tween.Run(.28f, t => ui.hardCard.alpha = 1f - t);
            band.anchoredPosition = new Vector2(0f, band.anchoredPosition.y);
            if (level != _levelNumber) { _hardCo = null; yield break; }

            // "Good luck!" floats up and fades, said softly
            var gl = ui.hardGoodLuck;
            gl.gameObject.SetActive(true); gl.alpha = 1f;
            ui.hardCard.alpha = 1f; band.gameObject.SetActive(false); badge.gameObject.SetActive(false); panel.gameObject.SetActive(false);
            if (praiseVoiceOn && art.goodLuckVoice != null) audioManager.Play(art.goodLuckVoice, .95f, 1f);
            var rt = gl.rectTransform;
            yield return Tween.Run(1.3f, t =>
            {
                float pop = t < .2f ? Ease.OutBack(t / .2f, 2.2f) : 1f;
                rt.localScale = new Vector3(pop, pop, 1f);
                rt.anchoredPosition = new Vector2(0f, Ease.OutCubic(t) * 70f);
                gl.alpha = t < .7f ? 1f : 1f - (t - .7f) / .3f;
            });
            gl.gameObject.SetActive(false);
            band.gameObject.SetActive(true); badge.gameObject.SetActive(true); panel.gameObject.SetActive(true);
            ui.hardCard.alpha = 0f;
            _hardCo = null;
        }

        static bool PointerPressed()
        {
            var p = UnityEngine.InputSystem.Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
        }
    }
}
