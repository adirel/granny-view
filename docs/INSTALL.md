# Installing Granny View

This guide is for the person setting up Granny View on Granny's computer. It takes about 5 minutes.
Requires Windows 10 (version 2004 or later) or Windows 11, 64-bit. Nothing else needs to be installed.

## First install

1. Download **`GrannyView-<version>-x64.zip`** from the [latest release](https://github.com/adirel/granny-view/releases)
   and unzip it (right-click → **Extract All…**).
2. Double-click **`Install.cmd`**. Windows asks once for administrator permission: this trusts the
   Granny View certificate. The app is then installed for the signed-in user and starts.
   *(If Windows SmartScreen warns about the file: **More info** → **Run anyway**.)*
3. **Check that it runs.** A small sun ☀ appears next to the clock (open the `^` arrow if it is hidden).
   Right-click the sun → **Settings** to check the save folder and language.
4. **Check that it starts with Windows.** **Task Manager → Startup apps**: *Granny View* should be **Enabled**.
5. **Set up AutoPlay (recommended).** **Settings → Bluetooth & devices → AutoPlay**: make sure
   *Use AutoPlay for all media and devices* is on, and set **Memory card** to **Copy new photos (Granny View)**.
6. **Test it.** Plug in the SD card or connect the camera. The window should open by itself with the new photos.

### Manual install (if Install.cmd does not work)

1. Double-click `GrannyView.cer` → **Install Certificate…** → **Local Machine** →
   **Place all certificates in the following store** → **Browse…** → **Trusted People** → **OK** → **Next** → **Finish**.
2. Double-click the `.msix` file → **Install**.

## How Granny View opens by itself

- It starts hidden with Windows and watches for cards and cameras, so it opens on its own when one is plugged in.
- It is also registered with **Windows AutoPlay** for memory cards, so it is offered in the pop-up that appears
  when a card is inserted. If the app was closed (Exit from the sun menu), AutoPlay starts it again.
  (Cameras are found by the running app only: Windows does not let this kind of app register for camera AutoPlay.)

## Updating

Download the newer zip, unzip it and double-click **`Install.cmd`** again.
The list of already-copied photos and the settings are kept.

## Uninstalling

**Settings → Apps → Installed apps → Granny View → Uninstall.**
Copied photos stay in the Pictures folder.

## If something goes wrong

Granny View keeps two small logs: `crash.log` (errors) and `detection.log` (which cards and cameras it noticed).
Windows keeps them in the app's private folder. Paste this into the File Explorer address bar to open it:

```
%LocalAppData%\Packages\GrannyView_7d5vdn9qtfn0p\LocalCache\Local\GrannyView
```

(If that folder does not exist, open `%LocalAppData%\Packages`, then the folder that starts with `GrannyView_`,
then `LocalCache\Local\GrannyView`.) Send both files along with a short description.

---

<div dir="rtl">

# התקנת Granny View

המדריך הזה מיועד למי שמתקין את האפליקציה במחשב של סבתא. זה לוקח בערך 5 דקות.
צריך Windows 10 (גרסה 2004 ומעלה) או Windows 11, ‏64 ביט. לא צריך להתקין שום דבר נוסף.

## התקנה ראשונה

1. מורידים את **`GrannyView-<version>-x64.zip`** מ[הגרסה האחרונה](https://github.com/adirel/granny-view/releases)
   ופורסים אותו (קליק ימני ← **חילוץ הכל…**).
2. לחיצה כפולה על **`Install.cmd`**. ‏Windows יבקש פעם אחת הרשאת מנהל, כדי לסמוך על התעודה של Granny View.
   אחר כך האפליקציה מותקנת למשתמש המחובר ונפתחת.
   *(אם SmartScreen מזהיר: **מידע נוסף** ← **הפעל בכל זאת**.)*
3. **לבדוק שהיא רצה.** שמש קטנה ☀ מופיעה ליד השעון (אם היא מוסתרת, פותחים את החץ `^`).
   קליק ימני על השמש ← **הגדרות** כדי לבדוק את תיקיית השמירה ואת השפה.
4. **לבדוק שהיא עולה עם המחשב.** **מנהל המשימות ← אפליקציות הפעלה**: *Granny View* צריכה להיות **מופעלת**.
5. **להגדיר הפעלה אוטומטית (AutoPlay, מומלץ).** **הגדרות ← Bluetooth ומכשירים ← הפעלה אוטומטית**:
   לוודא ש*השתמש בהפעלה אוטומטית לכל המדיה וההתקנים* מופעל, ולבחור ב**כרטיס זיכרון** את **העתקת תמונות חדשות (Granny View)**.
6. **לנסות.** מחברים את כרטיס ה-SD או את המצלמה. החלון אמור להיפתח לבד עם התמונות החדשות.

### התקנה ידנית (אם Install.cmd לא עובד)

1. לחיצה כפולה על `GrannyView.cer` ← **Install Certificate…** ← **Local Machine** ←
   **Place all certificates in the following store** ← **Browse…** ← **Trusted People** ← **OK** ← **Next** ← **Finish**.
2. לחיצה כפולה על קובץ ה-`.msix` ← **Install**.

## איך Granny View נפתחת לבד

- היא עולה ברקע עם Windows ומחכה לכרטיס או למצלמה, ונפתחת לבד כשמחברים אחד מהם.
- היא רשומה גם ב**הפעלה האוטומטית של Windows (AutoPlay)** לכרטיסי זיכרון, ולכן מופיעה בחלונית שקופצת
  כשמכניסים כרטיס. אם האפליקציה נסגרה (יציאה מתפריט השמש), AutoPlay מפעיל אותה מחדש.
  (מצלמה מזוהה רק כשהאפליקציה רצה: Windows לא מאפשר לאפליקציה מהסוג הזה להירשם ל-AutoPlay של מצלמות.)

## עדכון

מורידים את ה-zip החדש, פורסים אותו ולוחצים שוב לחיצה כפולה על **`Install.cmd`**.
האפליקציה ממשיכה לזכור אילו תמונות כבר הועתקו, וההגדרות נשמרות.

## הסרה

**הגדרות ← אפליקציות ← אפליקציות מותקנות ← Granny View ← הסרת התקנה.**
התמונות שהועתקו נשארות בתיקיית התמונות.

## אם משהו לא עובד

Granny View שומרת שני קבצי יומן קטנים: `crash.log` (שגיאות) ו-`detection.log` (אילו כרטיסים ומצלמות היא זיהתה).
הם נמצאים בתיקייה הפרטית של האפליקציה. מדביקים את זה בשורת הכתובת של סייר הקבצים:

<div dir="ltr">

```
%LocalAppData%\Packages\GrannyView_7d5vdn9qtfn0p\LocalCache\Local\GrannyView
```

</div>

(אם התיקייה לא קיימת: פותחים את `%LocalAppData%\Packages`, נכנסים לתיקייה שמתחילה ב-`GrannyView_`,
ואז ל-`LocalCache\Local\GrannyView`.) שלחו את שני הקבצים יחד עם תיאור קצר.

</div>
