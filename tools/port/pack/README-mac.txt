DEEPMAW for the Mac (test version)

Needs macOS 14 or newer. Runs on Macs with Apple's processor (M1 and newer) and on those with Intel's.
Nobody has started this version on a real Mac yet. If something goes wrong, please tell us what you see.

START
1. Double click the .zip. DEEPMAW.app appears. Drag it into the folder Applications.
2. Double click DEEPMAW. The Mac refuses the first time, because the game has no paid signature from Apple.
   Click "Done" (not "Move to Trash").
3. Open System Settings, Privacy & Security, scroll down to "DEEPMAW was blocked". Click "Open Anyway",
   then type your password. From now on a double click is enough.

If there is no such line: open the program Terminal, type this and press Return, then start the game again:
   xattr -dr com.apple.quarantine /Applications/DEEPMAW.app

The very first start takes a few minutes: the game prepares its pictures once and needs about 1 GB of free
disk space. Later starts are quick. Too slow? Settings, Picture, Graphics: Low.

KEYS      W A S D or arrows   move          Mouse        look around
          Left button or J    bite          Right button or F   heat ray (hold)
          Shift               dash          Space        stomp, rise in water
          E                   tail sweep    Q            atomic breath
          G                   guard         C            dive
          P or Esc            pause         M            sound off
          A controller works too. All keys can be changed in Settings.
          Powers come one after the other while you grow.

AIM       Eat what is smaller than you, grow, and swallow your rivals.
          Easiest to begin with: Free Play.

PLAYING TOGETHER
The Mac asks whether DEEPMAW may find devices on the local network. Answer "Allow", or friends in the
same house cannot join. Mac and Windows can play together if both have the same version of the game.
Title page: Together. One opens the match (Host a match), the others see it in the list and click it. A friend
somewhere else: the host presses "Invite over the internet" and sends the code that appears; the friend types it
in and presses Join. If the lobby says that no code works outside, it also says what helps.
Answered "Don't Allow"? System Settings, Privacy & Security, Local Network: switch DEEPMAW on, start it again.
Talking: Settings, Voice, switch the microphone on. The Mac asks once whether DEEPMAW may use it. Without it
you still hear your friends and can write. To change your mind: Privacy & Security, Microphone.

IT DOES NOT START
"DEEPMAW is damaged and can't be opened": it is not damaged, the Mac says this about programs without Apple's
paid signature. Use the Terminal line above.
"You can't use this version of the application with this version of macOS": the game needs macOS 14.
It stopped while loading: start it again, it then chooses the lowest graphics by itself.
Nothing happens: send the log, deepmaw.log in the folder "logs", see below.

WHERE THE SAVE LIES
In your home folder: Library/Application Support/DEEPMAW-game (in the Finder: Go, Go to Folder,
~/Library/Application Support/DEEPMAW-game). The folder "logs" in it tells what happened; send it if something fails.

REMOVE IT
Move DEEPMAW.app to the Trash, and the folder above if you do not want to keep the save.
