DEEPMAW - first playable version, for trying out

START     Unpack the whole folder, then double click DEEPMAW.exe.
          Windows may say it does not know the program: More info, Run anyway.
          Keep all files of the folder together. The very first start takes
          longer: a page with a bar prepares the pictures for your PC, once,
          and needs about 1 GB of free disk space. "Loading" before the first
          match can also take a minute or more; later matches load quickly.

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

DOES NOT  "The driver does not offer Vulkan": install the newest graphics driver
START?    from NVIDIA, AMD or Intel, restart the PC.
          Nothing happens at all: did you unpack the folder, or start it from
          inside the zip? Unpack first. Does your virus scanner hold it back?
          It stopped while loading: start it again, it then chooses the lowest
          graphics by itself. Still nothing: send me the log (see FILES).

WITH A    Both need this same version of the game, on Windows or on a Mac, in
FRIEND    any mixture. One of you opens the match, the others join. It costs
          nothing and needs no account.

          Who opens it:
          1. Title page: Together. Choose your monster, type your name.
          2. HOST A MATCH, choose Duel, Free Play, Story ..., OPEN THE MATCH.
          3. Windows asks once whether DEEPMAW may use the network: tick BOTH
             private and public networks, then Allow. Without it nobody gets
             in. (Said no by mistake? Windows Security, Firewall and network
             protection, Allow an app through firewall, DEEPMAW: tick both.)
          4. Friend in the same house: nothing more to do.
             Friend somewhere else: press "Friend elsewhere". The game asks
             your router to let your friend in and shows an address. Press
             "Copy the address" and send it to your friend.
          5. When your friend stands in the list: Begin.

          Who joins:
          Title page: Together. In the same house the match stands in the
          list: click it. Otherwise type the address you were sent, Join.
          Then press "I am ready".

          It does not work?
          "No router answers" or "your router said no": switch on UPnP in the
          settings of your router, or forward UDP port 47623 to your PC there.
          "Your provider puts several homes behind one address": then nobody
          can get in to you. Let your friend open the match instead.
          Neither of you can open one: install Tailscale (free for private
          use) on both PCs, sign in, share your PC with your friend there,
          and type the 100.x.x.x address it shows for the host's PC.
          "Your friend has another version": both unpack the same file again.
          "Nobody answers": step 3, and is the match still open?

          If the line breaks for a moment, the game connects again by itself.
          Your router closes the door again when you leave the match.

SLOW?     Settings, Graphics: Low, Medium, High, Ultra. It changes at once.

SEND ME   Please double click "Speed test.cmd" once. It plays eleven
          places at every graphics level by itself, five to six minutes, then
          shows a table. Press "Copy the result" and paste it into your message.

          The numbers are also in "DEEPMAW speed test result.txt" beside
          DEEPMAW.exe.

FILES     Press Windows+R and enter   %APPDATA%\DEEPMAW-game
          logs\deepmaw.log    what happened in the last game; send it if
                              something went wrong
          Deleting that folder also deletes your progress.
