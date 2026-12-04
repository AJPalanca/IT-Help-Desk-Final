using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ITHelpDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddTroubleshootingGuides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TroubleshootingGuides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Summary = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    Content = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TroubleshootingGuides", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "TroubleshootingGuides",
                columns: new[] { "Id", "Category", "Content", "Summary", "Title" },
                values: new object[,]
                {
                    { 1, "AccountAccess", "1. Check that Caps Lock is off and that you are typing your username correctly, then try signing in once more.\n2. If you still cannot sign in, select \"Forgot password?\" on the company sign-in page.\n3. Enter your work email address and select Next.\n4. Choose how to receive your verification code (text message, authenticator app, or personal email) and enter the code when it arrives.\n5. Create a new password. It must be at least 12 characters long and must not reuse one of your recent passwords.\n6. Sign in with your new password.\n7. Update the password on your other devices, such as your phone's email app, so they do not keep trying the old one and lock your account again.\n\nKeep your account safe:\n- Never share your password with anyone. The IT team will never ask you for it.\n- If you receive an unexpected password reset code, do not use it. Report it to IT.\n\nWhen to submit a ticket:\n- You did not set up a verification method, or you cannot access it.\n- Your account is still locked after you reset your password.\n- You think someone else may know or have changed your password.", "Forgot your password or locked out of your account? Use the self-service password reset to set a new password and get back to work.", "Reset Your Password" },
                    { 2, "Network", "1. Make sure Wi-Fi is turned on and that Airplane mode is off. Check the Wi-Fi icon in the corner of your screen.\n2. Check whether other people nearby can connect. If nobody can, the network itself may be down, so skip to the end of this guide.\n3. Select the Wi-Fi icon, disconnect from the network, wait 10 seconds, and connect again.\n4. Make sure you are connecting to the official office network and not a guest or unknown network.\n5. Move closer to a wireless access point, or away from thick walls and large metal objects.\n6. Restart your computer. This clears many temporary connection problems.\n7. If you can, try a wired network cable to see whether the problem is only with Wi-Fi.\n8. Open a web browser and visit a familiar website to confirm that the connection works.\n\nWhen to submit a ticket:\n- Several people in the same area cannot connect.\n- Your device cannot see the office network at all.\n- The connection still drops after you restart your computer.\nInclude your location (building, floor, and room) and the time the problem started.", "Cannot connect to Wi-Fi, or the connection keeps dropping? Work through these quick checks to get your device back online.", "Troubleshoot Wi-Fi Connectivity" },
                    { 3, "Hardware", "1. Check that the printer is turned on and that its display does not show an error message.\n2. Make sure the printer has paper and that the paper tray is pushed in all the way.\n3. If the display reports a paper jam, follow the instructions on the display to open the marked panel and gently remove the paper. Do not use tools, and do not touch parts marked as hot.\n4. Check that you selected the correct printer in the Print window. Printer names usually include the floor or room.\n5. Open the print queue (Settings > Bluetooth & devices > Printers & scanners, then select the printer). Cancel your stuck documents and print again.\n6. Restart your computer, then try printing again.\n7. Try printing a different document. If only one file fails, the problem may be with that file.\n\nWhen to submit a ticket:\n- The printer shows an error code or a hardware fault.\n- The paper jam cannot be cleared easily.\n- The toner or ink is low and you do not have a replacement.\n- The printer does not appear in your list of printers.\nInclude the printer's name or location and any error message shown on its display.", "Documents not printing, stuck in the queue, or coming out wrong? Try these simple steps before asking for help.", "Troubleshoot Printer Problems" },
                    { 4, "Software", "1. Wait a minute. Outlook can take longer to open after an update or when it is syncing a large mailbox.\n2. Close Outlook completely. Open Task Manager (press Ctrl + Shift + Esc), select Microsoft Outlook if it is listed, and select End task.\n3. Restart your computer, then open Outlook again.\n4. Open Outlook in safe mode: press Windows key + R, type outlook.exe /safe, and press Enter. If Outlook opens, an add-in may be causing the problem. Let IT know which add-ins you use.\n5. Check whether you can read your email in the web version of Outlook. If you can, your mailbox is working and the problem is with the app on your computer.\n6. Make sure your computer is connected to the internet and that Windows has finished installing any updates.\n\nWhen to submit a ticket:\n- Outlook still does not open after you restart your computer.\n- Outlook shows an error message. Take a screenshot or write down the exact wording.\n- You cannot access your email in the web version either.\nDo not delete or move Outlook data files yourself. Doing so can cause you to lose email.", "Outlook will not start, freezes while loading, or closes straight away? These steps fix the most common causes.", "Fix Outlook Not Opening" },
                    { 5, "Hardware", "1. Restart your computer. If you usually put it to sleep, a full restart clears memory and finishes pending updates.\n2. Close programs and browser tabs that you are not using.\n3. Open Task Manager (press Ctrl + Shift + Esc) and select Processes. Sort by CPU or Memory to see which programs are using the most resources. Save your work and close those programs if you do not need them.\n4. Check for updates: go to Settings > Windows Update and install any available updates, then restart.\n5. Check your free disk space in File Explorer under This PC. If the drive is almost full, empty the Recycle Bin and move or delete files you no longer need from your Downloads folder.\n6. Plug in your laptop. Some laptops run more slowly on battery power to save energy.\n7. Make sure the computer's air vents are not blocked and that it is not unusually hot.\n\nDo not turn off or uninstall security or antivirus software to speed up your computer.\n\nWhen to submit a ticket:\n- Your computer is still slow after you restart it and install updates.\n- You see unexpected pop-ups, warnings, or programs you did not install.\n- Your computer makes unusual noises, overheats, or shuts down on its own.", "Is your computer slow to start, open programs, or respond? These everyday checks often restore normal speed.", "Troubleshoot a Slow Computer" },
                    { 6, "Software", "1. Open the Company Portal app from the Start menu. It lists the software that is approved for your computer.\n2. Search for the application you need.\n3. Select the application, then select Install. Keep your computer turned on and connected to the network until the installation finishes.\n4. Restart your computer if you are asked to.\n5. Open the application from the Start menu to confirm that it works.\n6. If the installation fails, restart your computer and try again from the Company Portal.\n\nInstall software safely:\n- Only install software from the Company Portal. Do not download programs from websites, email attachments, or USB drives.\n- Do not try to bypass administrator prompts or security warnings. If you are asked for an administrator password, stop and contact IT.\n\nWhen to submit a ticket:\n- The application you need is not in the Company Portal.\n- The installation still fails after a restart. Include any error message.\n- The application needs a license or access that you do not have yet.", "Need a new application for your work? Learn how to install approved software safely and what to do if an installation fails.", "Install an Application" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TroubleshootingGuides");
        }
    }
}
