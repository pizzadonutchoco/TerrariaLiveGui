using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;
using Microsoft.Xna.Framework;

namespace LGCmds;

[ApiVersion(2, 1)]
public class Class1 : TerrariaPlugin
{
    public override string Name => "LGCmds";
    public override string Author => "Your Name";
    public override string Description => "Adds event management, player healing, utility, and Journey Mode commands.";
    public override Version Version => new Version(1, 0, 0);

    private Dictionary<int, Point> _pos1 = new();
    private Dictionary<int, Point> _pos2 = new();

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

        // 6. Command to research all items in Journey Mode
        Commands.ChatCommands.Add(new Command(
            "customplugin.admin",
            ResearchAllCommand,
            "researchall", "unlockall"
        ));

        // 7. WorldEdit Lite Commands (Added here so they work!)
        Commands.ChatCommands.Add(new Command("customplugin.admin", Pos1Command, "pos1"));
        Commands.ChatCommands.Add(new Command("customplugin.admin", Pos2Command, "pos2"));
        Commands.ChatCommands.Add(new Command("customplugin.admin", SetCommand, "set"));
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

    private void ResearchAllCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (!player.RealPlayer)
        {
            player.SendErrorMessage("Console cannot use this command.");
            return;
        }

        if (Main.GameMode != 3)
        {
            player.SendErrorMessage("This world is not in Journey Mode!");
            return;
        }

        bool targetAll = args.Parameters.Count > 0 && args.Parameters[0].ToLower() == "all";

        List<TSPlayer> targets = targetAll
            ? TShock.Players.Where(p => p != null && p.Active && p.RealPlayer).ToList()
            : new List<TSPlayer> { player };

        var sacrificesCatalog = Terraria.GameContent.Creative.CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId;

        foreach (TSPlayer target in targets)
        {
            for (int itemId = 1; itemId < ItemID.Count; itemId++)
            {
                // Use TryGetValue to safely check if the item can be researched
                if (sacrificesCatalog.TryGetValue(itemId, out int maxNeeded) && maxNeeded > 0)
                {
                    target.TPlayer.creativeTracker.ItemSacrifices.RegisterItemSacrifice(itemId, maxNeeded);
                }
            }
            TSPlayer.All.SendData(PacketTypes.PlayerInfo, "", target.Index);
            target.SendSuccessMessage("All Journey Mode items have been unlocked for you!");
        }

        if (targetAll)
        {
            player.SendSuccessMessage("Unlocked all Journey Mode research for every online player!");
        }
    }

    private void Pos1Command(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        _pos1[player.Index] = new Point(player.TileX, player.TileY);
        player.SendSuccessMessage($"Position 1 set to: ({player.TileX}, {player.TileY})");
    }

    private void Pos2Command(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        _pos2[player.Index] = new Point(player.TileX, player.TileY);
        player.SendSuccessMessage($"Position 2 set to: ({player.TileX}, {player.TileY})");
    }

    private void SetCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        if (!_pos1.ContainsKey(player.Index) || !_pos2.ContainsKey(player.Index))
        {
            player.SendErrorMessage("You must set both positions first using /pos1 and /pos2!");
            return;
        }

        if (args.Parameters.Count == 0 || !ushort.TryParse(args.Parameters.First(), out ushort tileId))
        {
            player.SendErrorMessage("Syntax: /set <tileId>");
            return;
        }

        Point p1 = _pos1[player.Index];
        Point p2 = _pos2[player.Index];

        int minX = Math.Min(p1.X, p2.X);
        int maxX = Math.Max(p1.X, p2.X);
        int minY = Math.Min(p1.Y, p2.Y);
        int maxY = Math.Max(p1.Y, p2.Y);

        int width = (maxX - minX) + 1;
        int height = (maxY - minY) + 1;
        int totalBlocks = width * height;
        int maxAllowedBlocks = 15000;

        if (totalBlocks > maxAllowedBlocks)
        {
            player.SendErrorMessage($"Selection is too large! ({totalBlocks} blocks). Maximum allowed is {maxAllowedBlocks}.");
            return;
        }

        int changed = 0;
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (WorldGen.InWorld(x, y))
                {
                    if (Main.tile[x, y] == null)
                    {
                        Main.tile[x, y] = new Terraria.Tile();
                    }

                    Main.tile[x, y].active(true);
                    Main.tile[x, y].type = tileId;
                    changed++;
                }
            }
        }

        int squareSize = Math.Max(width, height);
        TSPlayer.All.SendTileSquare(minX, minY, squareSize);
        player.SendSuccessMessage($"Successfully filled {changed} blocks with tile ID {tileId}!");
    }
    #endregion
}