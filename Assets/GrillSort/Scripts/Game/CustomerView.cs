using UnityEngine;
using UnityEngine.UI;

namespace GrillSort
{
    /// <summary>One customer behind the counter, standing above their own tray (authored in the scene).</summary>
    public sealed class CustomerView : MonoBehaviour
    {
        public RectTransform rect;
        public RectTransform body;     // animal (moves when arriving / leaving)
        public Image animal;
        /// <summary>Cut-out rig head (child of the body, same rect, pivot at the neck); off when the art has no rig.</summary>
        public Image head;
        /// <summary>Blink overlay on the head (child of <see cref="head"/>, anchored at its bottom-left); off between blinks.</summary>
        public Image eyes;
        /// <summary>Blink clock: seconds to the next blink, time into the current one (&lt; 0 = not blinking), how many
        /// blinks are left in this run (double blinks), and how long the eyes stay shut in a happy squint.</summary>
        [System.NonSerialized] public float nextBlink = 1f, blinkT = -1f, squint;
        [System.NonSerialized] public int blinksLeft;
        /// <summary>Head motion on top of the idle sway: a decaying wiggle (cheer) or shake (impatient), set by GameController.</summary>
        [System.NonSerialized] public float headKick, headKickT = 99f, headKickFreq = 9f;
        public RectTransform bubble;
        /// <summary>The order: a small skewer with the pieces this customer wants (Aaron 2026-11-21: "the orders could be skewers").</summary>
        public SkewerStack order;
        public Image check;
        /// <summary>Warm glow behind the order bubble, off until their tray is filled with the wrong food.</summary>
        public Image orderGlow;
        /// <summary>The bubble's card; turns warm yellow with the glow.</summary>
        public Image orderCard;
        public CanvasGroup group;
        /// <summary>A small icon that pops above the head (heart, sweat drop, anger mark, yummy face).</summary>
        public Image emote;

        // CustomersPeople_v2 put every eye line at the same height (284 of 512), lower than the old set: body raised to match
        // v2 people (2026-12-04, Art/V2/Customers, 512 px = BodySize design px, cut at the hips, bottom-aligned): the hips sit
        // 74 px behind the counter top like the approved mockup, so the tallest head reaches ~282 px above it
        // v2.1: 400 and standing 70 px lower (even cast at one face size / eye line; the card over the head is gone, so faces
        // stay big and clear; bodies go behind the counter)
        // v3 (2026-12-04, Foodie Fever proportions): head-and-shoulders busts cut at the chest; at 440 the face is ~120 px wide
        // (11% of the screen, like Foodie Fever) and a head is about one food piece; the chest cut sits 16 px behind the
        // counter top, eyes ~190 px above it
        public const float BodySize = 440f, BodyY = -64f + 40f + BodySize * .5f, BubbleY = 352f;
        /// <summary>Body y when sunk behind the counter (before arriving / after leaving). Aaron 2026-12-16: the bun lady's
        /// bun still showed over the counter at BodyY - 330; a whole body height (+ the head's wiggle room) hides anyone.
        /// The counter front layer covers everything below the counter top, so sinking further never shows below it.</summary>
        public const float SunkY = BodyY - BodySize - 40f;
        /// <summary>Order bubble size and the box its skewer fits in (design px).</summary>
        public const float BubbleW = 200f, OrderBoxW = 160f, OrderBoxH = 84f, OrderBoxY = 8f;
        /// <summary>
        /// Box the WHOLE order skewer fits in, stick ends included (Aaron 2026-11-25: the order skewers overlapped each
        /// other; the stick used to poke out of the bubble). Inside the bubble's rounded body with a margin.
        /// </summary>
        public const float OrderFitW = 168f, OrderFitH = 84f;
        /// <summary>Space kept between neighbouring bubbles (customer-slot px); bubbles shrink to keep it.</summary>
        public const float BubbleGap = 12f;
        /// <summary>Bubble scale for the current row (1 = full size); set in GameController.BindCustomers.</summary>
        [System.NonSerialized] public float bubbleScale = 1f;
        public Vector3 BubbleSize => new Vector3(bubbleScale, bubbleScale, 1f);
        /// <summary>Tilt of the order skewer in the bubble: nearly flat, handle on the right.</summary>
        public const float OrderTilt = -80f;
        /// <summary>Where the emote pops: next to the head, on the right, under the bubble (customer-slot px).</summary>
        public static readonly Vector2 EmotePos = new Vector2(112f, 262f);
        /// <summary>v2 plate on the counter (counter-overlay px from the counter top): plate width / centre, where the
        /// served skewer lands, and the NICE! sticker under it.</summary>
        public const float PlateW = 176f, PlateY = -34f, PraiseY = -118f, PlateSkewerLen = 168f;
        /// <summary>Praise word font size (plate px) and the sparkles around it (x, y, width).</summary>
        public const float PraiseFont = 76f;
        public static readonly Vector3[] PraiseSparkles = { new Vector3(-150, 38, 40), new Vector3(156, 30, 34), new Vector3(-118, -36, 26), new Vector3(132, -40, 30), new Vector3(10, 62, 24) };
        public RectTransform plate, praise;
        public SkewerStack plateFood;
        /// <summary>v2.1 waiting customers at the left of the row (x in the customers layer).</summary>
        public static readonly float[] QueueX = { -452f, -514f };
        /// <summary>Dashed ring on the plate (unused since 2026-12-07: the order is in the chat bubble again, the plate
        /// starts empty).</summary>
        public Image plateRing;
        public CanvasGroup plateFoodGroup;
        [System.NonSerialized] public bool plateServed;
        /// <summary>Plate size factor (0..1) on top of StageLayout.PlateScale: the plate pops in with its customer and
        /// leaves with them (GameController.SyncPlates applies it every frame).</summary>
        [System.NonSerialized] public float plateK = 1f;
        public TMPro.TextMeshProUGUI praiseText, plus;
        public Image[] praiseStars;   // the sparkles around the praise word (name kept so the scene keeps its references)

        [System.NonSerialized] public int food = -1;
        [System.NonSerialized] public bool busy;
        /// <summary>Tray this customer's order is sorted into.</summary>
        [System.NonSerialized] public int tray = -1;
        /// <summary>Which person (index into GameArt.customers / customersHappy / customersAngry).</summary>
        [System.NonSerialized] public int face;
        /// <summary>Seconds since this customer last had something happen (served piece, arrival): drives impatience.</summary>
        [System.NonSerialized] public float waited;
        [System.NonSerialized] public int who;   // id of the person standing here (GameController.Moods keeps their mood by it)
        /// <summary>True while a hop / cheer animates the body (the idle breathing leaves it alone).</summary>
        [System.NonSerialized] public bool anim;
        [System.NonSerialized] public Coroutine moodCo;
    }
}
