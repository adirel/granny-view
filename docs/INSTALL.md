# Installing Granny View

This guide is for the person setting up Granny View on Granny's computer. It takes about 5 minutes.
You need two files from the [latest release](https://github.com/adirel/granny-view/releases):
`GrannyView.cer` and `GrannyView_<version>_x64.msix`.

## First install

1. **Trust the certificate (one time only).** Double-click `GrannyView.cer` → **Install Certificate…** →
   choose **Local Machine** → **Place all certificates in the following store** → **Browse…** →
   **Trusted People** → **OK** → **Next** → **Finish**. (Windows asks for administrator permission.)
2. **Install the app.** Double-click the `.msix` file → **Install**.
3. **Check that it runs.** A small sun ☀ appears next to the clock (open the `^` arrow if it is hidden).
   Right-click the sun → **Settings** to check the save folder and language.
4. **Check that it starts with Windows.** Open **Task Manager → Startup apps**; *Granny View* should be **Enabled**.
5. **Test it.** Plug in the SD card or connect the camera. The window should open by itself with the new photos.

## Updating

Download the newer `.msix` from the releases page and double-click it → **Update**.
The certificate does not need to be installed again, and the list of already-copied photos is kept.

## Uninstalling

**Settings → Apps → Installed apps → Granny View → Uninstall.**
Copied photos stay in the Pictures folder.

## If something goes wrong

Errors are written to `%LocalAppData%\GrannyView\crash.log`. Send that file along with a short description.

---

<div dir="rtl">

# התקנת Granny View

המדריך הזה מיועד למי שמתקין את האפליקציה במחשב של סבתא. זה לוקח בערך 5 דקות.
צריך שני קבצים מ[הגרסה האחרונה](https://github.com/adirel/granny-view/releases):
`GrannyView.cer` ו-`GrannyView_<version>_x64.msix`.

## התקנה ראשונה

1. **לסמוך על התעודה (פעם אחת בלבד).** לחיצה כפולה על `GrannyView.cer` ← **Install Certificate…** ←
   **Local Machine** ← **Place all certificates in the following store** ← **Browse…** ←
   **Trusted People** ← **OK** ← **Next** ← **Finish**. (Windows יבקש הרשאת מנהל.)
2. **להתקין את האפליקציה.** לחיצה כפולה על קובץ ה-`.msix` ← **Install**.
3. **לבדוק שהיא רצה.** שמש קטנה ☀ מופיעה ליד השעון (אם היא מוסתרת, פותחים את החץ `^`).
   קליק ימני על השמש ← **הגדרות** כדי לבדוק את תיקיית השמירה ואת השפה.
4. **לבדוק שהיא עולה עם המחשב.** **מנהל המשימות ← אפליקציות הפעלה**: *Granny View* צריכה להיות **מופעלת**.
5. **לנסות.** מחברים את כרטיס ה-SD או את המצלמה. החלון אמור להיפתח לבד עם התמונות החדשות.

## עדכון

מורידים את קובץ ה-`.msix` החדש מעמוד הגרסאות, לחיצה כפולה ← **Update**.
לא צריך להתקין שוב את התעודה, והאפליקציה ממשיכה לזכור אילו תמונות כבר הועתקו.

## הסרה

**הגדרות ← אפליקציות ← אפליקציות מותקנות ← Granny View ← הסרת התקנה.**
התמונות שהועתקו נשארות בתיקיית התמונות.

## אם משהו לא עובד

שגיאות נכתבות לקובץ `%LocalAppData%\GrannyView\crash.log`. שלחו את הקובץ יחד עם תיאור קצר.

</div>
