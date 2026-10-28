using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using Microsoft.Xna.Framework;

namespace LGCmds;

[ApiVersion(2, 1)]
public class Class1 : TerrariaPlugin
{
    public override string Name => "LGCmds";
    public override string Author => "Your Name";
    public override string Description => "Adds event management, player healing, and fun utility commands.";
    public override Version Version => new Version(1, 0, 0);

    public Class1(Main game) : base(game) { }

    public override void Initialize()
    {
        // 1. Command to start invasions
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            InvasionCommand,
            "invasion", "startinvasion"
        ));

        // 2. Command to start/stop a Blood Moon
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            BloodMoonCommand,
            "bloodmoon", "bm"
        ));

        // 3. Command to start a Solar Eclipse
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            EclipseCommand,
            "eclipse", "solareclipse"
        ));

        // 4. Command to heal self or another player
        Commands.ChatCommands.Add(new Command(
            "customplugin.heal",
            HealCommand,
            "heal", "hp"
        ));

        // 5. Command to launch a player high into the air
        Commands.ChatCommands.Add(new Command(
            "customplugin.fun",
            LaunchCommand,
            "launch", "rocket"
        ));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Clean up resources if needed
        }
        base.Dispose(disposing);
    }

    #region Command Handlers

    private void InvasionCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count == 0)
        {
            player.SendErrorMessage("Syntax: /invasion <goblin | pirate | martian | frost | pumpkin>");
            return;
        }

        string choice = args.Parameters[0].ToLower();

        switch (choice)
        {
            case "goblin":
                Main.StartInvasion(1);
                TSPlayer.All.SendMessage("A Goblin Army is approaching!", Color.Purple);
                break;

            case "frost":
                Main.StartInvasion(2);
                TSPlayer.All.SendMessage("The Frost Legion has arrived!", Color.LightBlue);
                break;

            case "pirate":
                Main.StartInvasion(3);
                TSPlayer.All.SendMessage("Pirates are invading!", Color.Gold);
                break;

            case "martian":
                Main.StartInvasion(4);
                TSPlayer.All.SendMessage("Martians are invading!", Color.LimeGreen);
                break;

            case "pumpkin":
                Main.startPumpkinMoon();
                TSPlayer.All.SendMessage("The Pumpkin Moon is rising...", Color.Orange);
                break;

            default:
                player.SendErrorMessage("Invalid invasion! Options: goblin, pirate, martian, frost, pumpkin");
                break;
        }
    }

    private void BloodMoonCommand(CommandArgs args)
    {
        if (!Main.dayTime)
        {
            Main.bloodMoon = !Main.bloodMoon;

            // Use WorldInfo here
            TSPlayer.All.SendData(PacketTypes.WorldInfo);

            if (Main.bloodMoon)
            {
                TSPlayer.All.SendMessage("The Blood Moon is rising...", Color.Red);
            }
            else
            {
                TSPlayer.All.SendSuccessMessage("The Blood Moon has ended.");
            }
        }
        else
        {
            Main.dayTime = false;
            Main.time = 0;
            Main.bloodMoon = true;

            TSPlayer.All.SendData(PacketTypes.WorldInfo);
            TSPlayer.All.SendMessage("Night falls... The Blood Moon is rising!", Color.Red);
        }
    }

    private void EclipseCommand(CommandArgs args)
    {
        if (Main.dayTime)
        {
            Main.eclipse = !Main.eclipse;

            // Use WorldInfo here
            TSPlayer.All.SendData(PacketTypes.WorldInfo);

            if (Main.eclipse)
            {
                TSPlayer.All.SendMessage("A solar eclipse is happening!", Color.Orange);
            }
            else
            {
                TSPlayer.All.SendSuccessMessage("The solar eclipse has ended.");
            }
        }
        else
        {
            Main.dayTime = true;
            Main.time = 0;
            Main.eclipse = true;

            TSPlayer.All.SendData(PacketTypes.WorldInfo);
            TSPlayer.All.SendMessage("Day breaks... A solar eclipse is happening!", Color.Orange);
        }
    }

    private void HealCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count > 0)
        {
            string targetName = string.Join(" ", args.Parameters);
            List<TSPlayer> found = TSPlayer.FindByNameOrID(targetName);

            if (found.Count == 0)
            {
                player.SendErrorMessage("Player not found.");
                return;
            }
            if (found.Count > 1)
            {
                player.SendErrorMessage("Multiple players found matching that name.");
                return;
            }

            TSPlayer target = found[0];
            target.Heal(target.TPlayer.statLifeMax2);
            target.SendSuccessMessage($"You were healed by {player.Name}!");
            player.SendSuccessMessage($"Healed {target.Name}.");
        }
        else
        {
            if (!player.RealPlayer)
            {
                player.SendErrorMessage("Console must specify a player target.");
                return;
            }

            player.Heal(player.TPlayer.statLifeMax2);
            player.SendSuccessMessage("You have been fully healed!");
        }
    }

    private void LaunchCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count == 0)
        {
            player.SendErrorMessage("Syntax: /launch <player>");
            return;
        }

        string targetName = string.Join(" ", args.Parameters);
        List<TSPlayer> found = TSPlayer.FindByNameOrID(targetName);

        if (found.Count == 0)
        {
            player.SendErrorMessage("Player not found.");
            return;
        }

        TSPlayer target = found[0];

        target.TPlayer.velocity = new Vector2(0, -25f);
        TSPlayer.All.SendData(PacketTypes.PlayerInfo, "", target.Index);

        target.SendInfoMessage("3... 2... 1... Liftoff!");
        player.SendSuccessMessage($"Launched {target.Name} into space!");
    }

    #endregion
}