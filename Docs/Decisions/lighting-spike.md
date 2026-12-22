# Lighting spike: decision memo (#81)

> **Decision (Yam, 2026-12-22): option B**, normal maps generated from the sprites' silhouettes. This memo recommended A; Yam chose B. The "don't change existing art" decision stays: no hand edits to the art. Roll-out: #92 (night scene, softer darkness), #94 (light on hits), #96 (menus).

<div dir="rtl">

**החלטה (ים, 22.12.2026): אופציה ב'**, מפות נורמל שנוצרות אוטומטית מצורת הספרייטים. המסמך הזה המליץ על א', וים בחר ב'. ההחלטה "לא משנים את האמנות הקיימת" נשארת. הפריסה: #92 (סצנת הלילה, חושך רך יותר), #94 (אור בפגיעות), #96 (מסכי התפריט).

**ים, בקצרה:** בנינו שלוש אפשרויות תאורה לסצנת הלילה, בעותק של TestNight (#82).
**A, אורות בלבד:** זו הקפיצה הגדולה. הרקע הופך לכחול-לילה, יש בריכת אור כתומה על קו הסכנה, והאסם מקבל קו ירח קר. האמנות לא משתנה, והעלות כמעט אפסית.
**B, מפות נורמל שנוצרו אוטומטית:** בגודל רגיל כמעט אי אפשר להבדיל בינה לבין A, וכמות ציורי הספרייטים מוכפלת.
**C, מפות רק לגיבורים:** הזאבוטים והחזיר מקבלים נפח ונפרדים הכי טוב מהקיר, אבל זה שינוי באמנות והיא היקרה מכולן.
**בדפדפן (WebGL):** כל האפשרויות עובדות ומוצגות נכון, ב-72 פריימים לשנייה על המחשב שלך. טלפונים ומחשבים חלשים עוד לא נבדקו.
**ההמלצה שלי:** לפרוס עכשיו את A, ולא להשקיע ב-B. את C כדאי לשקול אחר כך, רק אם תחליט לפתוח את ההחלטה "לא משנים את האמנות הקיימת".
**השאלה אליך:** האם ההחלטה הזו נשארת?

</div>

**Captures:** Yam, open the full clips and stills on [#82, final comment](https://github.com/yam-chay/Pigle/issues/82). All runs share the same seed, throw and camera.
Clips: [Before](https://github.com/user-attachments/assets/9c394fa4-f7bd-4602-af5f-f5c088d1d756) · [A](https://github.com/user-attachments/assets/0cb2521a-f347-4d4a-9e06-e44409bddb88) · [B](https://github.com/user-attachments/assets/ab4d7812-1d4d-4db3-afca-bad0ef13fbf5) · [C](https://github.com/user-attachments/assets/ea7bdb6c-fd31-4b2d-b917-1141649b490b) · [all four](https://github.com/user-attachments/assets/a71ca0e9-68cb-4680-a193-fe59a8e84848).
Stills: [Before](https://github.com/user-attachments/assets/32b52abf-8ccd-4ec1-b9a8-79f13bcddfbc) · [A](https://github.com/user-attachments/assets/00a993d4-dafd-46d5-89c9-a1fde19ca2ae) · [B](https://github.com/user-attachments/assets/8da8de39-7c22-4490-b010-546d7e86fbff) · [C](https://github.com/user-attachments/assets/f9345e71-ba9d-4e42-a118-58a2648e2f2b) · [A/B/C close-up](https://github.com/user-attachments/assets/89bf1df0-2656-408a-8cc7-629780723e8a) · [dawn](https://github.com/user-attachments/assets/bbfdce10-2120-49f5-a059-6e97d49ea5e2) · [day barn](https://github.com/user-attachments/assets/64ad5aeb-b0c4-46cb-907d-602539c569c7).

> I wrote this memo in a cloud session, which cannot download the attachments. The "Look" lines come from the orchestrating session's description of the stills and from the readability notes in #82. I did not see the images myself, so check them against the captures.

**Inventory now:** Renderer2D uses the 4 default blend styles, light texture scale 0.5 and no renderer features. TestNight has 1 white Global light at intensity 1. All world sprites are Lit: barn, holds, pegs, pig, robots, stones, backgrounds and the danger line. The trajectory line and the stone trail are Unlit, and the UI is a screen overlay. Post-processing is off and there are no sprite atlases.

Costs come from the editor at 1280×720, averaged over 717 frames, with the same run for all four. Before: 1 light, 79 draws, 15 SetPass calls.

WebGL numbers come from a [browser test of the spike scene](https://github.com/yam-chay/Pigle/issues/82#issuecomment-7933481433) on Yam's PC (RTX 3070, 1024×640): night 1, about 8 wolfbots, no throws, two runs of 130 frames each. They are not comparable with the editor draw counts, only with each other.

| | A: lights only | B: generated maps | C: authored heroes |
|---|---|---|---|
| **Look** | Big mood jump over Before: night-blue background, warm pool at the danger line, cold moon edge on the barn trim. Wolfbots turn blue-grey and stand out a little less. | At normal size, nearly the same as A, with slightly more edge contrast. | Wolfbots and pig gain round, sphere-like volume and separate best from the wall. In the close-up, A, B and C differ only subtly. |
| **Art change** | None. | No hand edits. 18 maps are generated from the sprites: barn, pegs, stones, pig and wolfbot. | Normal and rim maps for the pig, the wolfbot and 4 stones. In the spike these were made by a script, not painted. A real version means painted maps, which is an art change. |
| **Cost** | 5 lights, 83 draws, 22 SetPass calls. No extra memory. | 5 lights. Draws ×1.9 (151), 31 SetPass calls, +4.5 MB of maps (3 of them uncompressed). | 6 lights. Draws ×2.4 (188), SetPass ×4.7 (70), +3.1 MB. 62 draws fall outside the SRP Batcher (15 before). |
| **WebGL, per frame** (Before: 1.7 / 1.7 ms CPU, 23 / 19 draws) | 1.9 / 2.1 ms CPU, 25 / 23 draws. | 2.3 / 2.5 ms CPU, 44 / 41 draws. | 2.5 / 2.6 ms CPU, 59 / 57 draws. |
| **Roll-out** | Small: place the lights in each night scene and tune the values in the Inspector. | Medium: move the generator into the pipeline, regenerate maps on every sprite change, and fix the sizes that are not a multiple of 4. | Large: an artist paints maps for every hero sprite and variant, and we find and fix the cause of the extra draws. |
| **Risks** | Wolfbots are a little less readable, and broken wolfbots are dimmer. | Doubles the sprite draws for a difference that is hard to see. | Most expensive on WebGL. It reopens the art decision and needs painted maps to beat the script version. |

**Still open for all options:**
- **WebGL works, but only on a fast PC so far.** The build has 0 errors, and Before, A, B and C all render correctly and hold the screen's 72 fps. Phones, weak laptops, Firefox, Safari and a big chain in the browser were not tested. GPU time stayed under 2.4 ms but was too noisy to rank the options.
- **The CPU times include the spike script**, which checks every sprite every frame in all four versions. A real version must not do that.
- **The night-to-day fade was not checked by eye.** The spike script fades the lights with `NightFlow.Daylight`, but no capture shows it. The dawn sweep itself plays in night colours.
- The cause of C's extra draws was not traced.
- The stone and its trail stay small in all three options. The lights do not help them.
- Broken wolfbots are dimmer than Before in all three options.

**Recommendation:** Roll out **A** as the lighting pass. It gives nearly all of the visible gain, costs about +4 draws, and keeps the art untouched. On WebGL it added about 0.2 to 0.4 ms of CPU per frame on a fast PC. Before it ships, test it on a weaker device, check the night-to-day fade, and lift the wolfbots and broken wolfbots back to their old readability. Skip **B**. Keep **C** as a later, separate task, painted maps for the pig and wolfbots only, and start it only if you open the art decision and A's numbers on a weaker device leave room.

**The one question for Yam:** Does the "don't change existing art" decision stay? If yes, we roll out A and drop C. If no, C becomes a painted-maps task for the hero sprites, after A.
