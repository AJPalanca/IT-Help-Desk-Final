using ITHelpDesk.Models;

namespace ITHelpDesk.Data;

/// <summary>
/// The six fictional troubleshooting guides. They are seeded with EF Core HasData,
/// so they are part of the migrations and keep the same IDs on every database.
/// </summary>
public static class GuideSeedData
{
    /// <summary>Builds the seeded guides, with stable IDs 1 to 6.</summary>
    public static IReadOnlyList<TroubleshootingGuide> CreateGuides()
    {
        return
        [
            new TroubleshootingGuide
            {
                Id = 1,
                Title = "Reset Your Password",
                Category = TicketCategory.AccountAccess,
                Summary = "Forgot your password or locked out of your account? Use the self-service password reset " +
                          "to set a new password and get back to work.",
                Content = Lines(
                    "1. Check that Caps Lock is off and that you are typing your username correctly, then try signing in once more.",
                    "2. If you still cannot sign in, select \"Forgot password?\" on the company sign-in page.",
                    "3. Enter your work email address and select Next.",
                    "4. Choose how to receive your verification code (text message, authenticator app, or personal email) and enter the code when it arrives.",
                    "5. Create a new password. It must be at least 12 characters long and must not reuse one of your recent passwords.",
                    "6. Sign in with your new password.",
                    "7. Update the password on your other devices, such as your phone's email app, so they do not keep trying the old one and lock your account again.",
                    "",
                    "Keep your account safe:",
                    "- Never share your password with anyone. The IT team will never ask you for it.",
                    "- If you receive an unexpected password reset code, do not use it. Report it to IT.",
                    "",
                    "When to submit a ticket:",
                    "- You did not set up a verification method, or you cannot access it.",
                    "- Your account is still locked after you reset your password.",
                    "- You think someone else may know or have changed your password."),
            },
            new TroubleshootingGuide
            {
                Id = 2,
                Title = "Troubleshoot Wi-Fi Connectivity",
                Category = TicketCategory.Network,
                Summary = "Cannot connect to Wi-Fi, or the connection keeps dropping? Work through these quick checks " +
                          "to get your device back online.",
                Content = Lines(
                    "1. Make sure Wi-Fi is turned on and that Airplane mode is off. Check the Wi-Fi icon in the corner of your screen.",
                    "2. Check whether other people nearby can connect. If nobody can, the network itself may be down, so skip to the end of this guide.",
                    "3. Select the Wi-Fi icon, disconnect from the network, wait 10 seconds, and connect again.",
                    "4. Make sure you are connecting to the official office network and not a guest or unknown network.",
                    "5. Move closer to a wireless access point, or away from thick walls and large metal objects.",
                    "6. Restart your computer. This clears many temporary connection problems.",
                    "7. If you can, try a wired network cable to see whether the problem is only with Wi-Fi.",
                    "8. Open a web browser and visit a familiar website to confirm that the connection works.",
                    "",
                    "When to submit a ticket:",
                    "- Several people in the same area cannot connect.",
                    "- Your device cannot see the office network at all.",
                    "- The connection still drops after you restart your computer.",
                    "Include your location (building, floor, and room) and the time the problem started."),
            },
            new TroubleshootingGuide
            {
                Id = 3,
                Title = "Troubleshoot Printer Problems",
                Category = TicketCategory.Hardware,
                Summary = "Documents not printing, stuck in the queue, or coming out wrong? Try these simple steps " +
                          "before asking for help.",
                Content = Lines(
                    "1. Check that the printer is turned on and that its display does not show an error message.",
                    "2. Make sure the printer has paper and that the paper tray is pushed in all the way.",
                    "3. If the display reports a paper jam, follow the instructions on the display to open the marked panel and gently remove the paper. Do not use tools, and do not touch parts marked as hot.",
                    "4. Check that you selected the correct printer in the Print window. Printer names usually include the floor or room.",
                    "5. Open the print queue (Settings > Bluetooth & devices > Printers & scanners, then select the printer). Cancel your stuck documents and print again.",
                    "6. Restart your computer, then try printing again.",
                    "7. Try printing a different document. If only one file fails, the problem may be with that file.",
                    "",
                    "When to submit a ticket:",
                    "- The printer shows an error code or a hardware fault.",
                    "- The paper jam cannot be cleared easily.",
                    "- The toner or ink is low and you do not have a replacement.",
                    "- The printer does not appear in your list of printers.",
                    "Include the printer's name or location and any error message shown on its display."),
            },
            new TroubleshootingGuide
            {
                Id = 4,
                Title = "Fix Outlook Not Opening",
                Category = TicketCategory.Software,
                Summary = "Outlook will not start, freezes while loading, or closes straight away? These steps fix " +
                          "the most common causes.",
                Content = Lines(
                    "1. Wait a minute. Outlook can take longer to open after an update or when it is syncing a large mailbox.",
                    "2. Close Outlook completely. Open Task Manager (press Ctrl + Shift + Esc), select Microsoft Outlook if it is listed, and select End task.",
                    "3. Restart your computer, then open Outlook again.",
                    "4. Open Outlook in safe mode: press Windows key + R, type outlook.exe /safe, and press Enter. If Outlook opens, an add-in may be causing the problem. Let IT know which add-ins you use.",
                    "5. Check whether you can read your email in the web version of Outlook. If you can, your mailbox is working and the problem is with the app on your computer.",
                    "6. Make sure your computer is connected to the internet and that Windows has finished installing any updates.",
                    "",
                    "When to submit a ticket:",
                    "- Outlook still does not open after you restart your computer.",
                    "- Outlook shows an error message. Take a screenshot or write down the exact wording.",
                    "- You cannot access your email in the web version either.",
                    "Do not delete or move Outlook data files yourself. Doing so can cause you to lose email."),
            },
            new TroubleshootingGuide
            {
                Id = 5,
                Title = "Troubleshoot a Slow Computer",
                Category = TicketCategory.Hardware,
                Summary = "Is your computer slow to start, open programs, or respond? These everyday checks often " +
                          "restore normal speed.",
                Content = Lines(
                    "1. Restart your computer. If you usually put it to sleep, a full restart clears memory and finishes pending updates.",
                    "2. Close programs and browser tabs that you are not using.",
                    "3. Open Task Manager (press Ctrl + Shift + Esc) and select Processes. Sort by CPU or Memory to see which programs are using the most resources. Save your work and close those programs if you do not need them.",
                    "4. Check for updates: go to Settings > Windows Update and install any available updates, then restart.",
                    "5. Check your free disk space in File Explorer under This PC. If the drive is almost full, empty the Recycle Bin and move or delete files you no longer need from your Downloads folder.",
                    "6. Plug in your laptop. Some laptops run more slowly on battery power to save energy.",
                    "7. Make sure the computer's air vents are not blocked and that it is not unusually hot.",
                    "",
                    "Do not turn off or uninstall security or antivirus software to speed up your computer.",
                    "",
                    "When to submit a ticket:",
                    "- Your computer is still slow after you restart it and install updates.",
                    "- You see unexpected pop-ups, warnings, or programs you did not install.",
                    "- Your computer makes unusual noises, overheats, or shuts down on its own."),
            },
            new TroubleshootingGuide
            {
                Id = 6,
                Title = "Install an Application",
                Category = TicketCategory.Software,
                Summary = "Need a new application for your work? Learn how to install approved software safely " +
                          "and what to do if an installation fails.",
                Content = Lines(
                    "1. Open the Company Portal app from the Start menu. It lists the software that is approved for your computer.",
                    "2. Search for the application you need.",
                    "3. Select the application, then select Install. Keep your computer turned on and connected to the network until the installation finishes.",
                    "4. Restart your computer if you are asked to.",
                    "5. Open the application from the Start menu to confirm that it works.",
                    "6. If the installation fails, restart your computer and try again from the Company Portal.",
                    "",
                    "Install software safely:",
                    "- Only install software from the Company Portal. Do not download programs from websites, email attachments, or USB drives.",
                    "- Do not try to bypass administrator prompts or security warnings. If you are asked for an administrator password, stop and contact IT.",
                    "",
                    "When to submit a ticket:",
                    "- The application you need is not in the Company Portal.",
                    "- The installation still fails after a restart. Include any error message.",
                    "- The application needs a license or access that you do not have yet."),
            },
        ];
    }

    // Joins lines with "\n" so the stored text is the same on every operating system.
    private static string Lines(params string[] lines) => string.Join("\n", lines);
}
