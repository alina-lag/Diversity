using Menu.Remix.MixedUI;
using System;
using UnityEngine;

namespace Diversity
{
	public class DiversityOptions : OptionInterface
	{
		public static DiversityOptions Instance { get; private set; } = new DiversityOptions();


		public Configurable<string> Reinforcement_protection;
		public ReinforcementTarget ReinforcementTargetValue =>
			Enum.TryParse<ReinforcementTarget>(Reinforcement_protection.Value, out var res) ? res : ReinforcementTarget.Descendant;

		public Configurable<string> Allow_biting;
		public BiteTarget AllowBitingValue =>
			Enum.TryParse<BiteTarget>(Allow_biting.Value, out var res) ? res : BiteTarget.Martyr;

		private DiversityOptions()
		{
			Reinforcement_protection = this.config.Bind("Reinforcement_protection", ReinforcementTarget.Descendant.ToString(),
				new ConfigurableInfo("Prevent hypothermia death via karma reinforcement for:",
				new ConfigAcceptableList<string>(Enum.GetNames(typeof(ReinforcementTarget)))));

			Allow_biting = this.config.Bind("Allow_biting", BiteTarget.Martyr.ToString(),
				new ConfigurableInfo("Allow the use of biting ability for:",
				new ConfigAcceptableList<string>(Enum.GetNames(typeof(BiteTarget)))));
		}

		public enum ReinforcementTarget
		{
			All,
			Saint,
			Descendant,
			None
		}
		public enum BiteTarget
		{
			All,
			Slugcats,
			NotFrugivore,
			Martyr,
			None
		}

		public override void Initialize()
		{
			base.Initialize();
			var tabMain = new OpTab(this, "Main");
			var tabCleaner = new OpTab(this, "Cleaner");
			var tabDescendant = new OpTab(this, "Descendant");
			var tabMartyr = new OpTab(this, "Martyr");
			var tabSparkler = new OpTab(this, "Sparkler");
			var tabTinkerer = new OpTab(this, "Tinkerer");
			var tabCompatibility = new OpTab(this, "Fun Stuff");
			this.Tabs = new OpTab[] { tabMain, tabCleaner, tabDescendant, tabMartyr, tabSparkler, tabTinkerer, tabCompatibility };

			tabMain.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "General Options", true),
				new OpLabel(20f, 525f, "Special Interactions", false),
				new OpKeyBinder(DiversityOptions.SpecialNoWatcher, new Vector2(30f, 490f), new Vector2(90f, 30f), true, 0)
				{
					description = "Keycode for Cleaner's Gas Jump, Descendant's Bomb Jump, Tinkerer's crafting, Martyr's Ghost Space," +
					"and Flasher's flashing. Default is V. If no key is set, The Watcher's Special keybind is used instead, if available"
				},
				new OpLabel(190f, 520f, "Lightweight", false),
				new OpCheckBox(DiversityOptions.Lightweight_bonus, new Vector2(150f, 520f))
				{
					description = "Allow weight-based mechanic for all slugcats when on, or only max-karma Martyr when off"
				},
				new OpLabel(190f, 490f, "Lightweight delay", false),
				new OpDragger(DiversityOptions.Lightweight_number, new Vector2(150f, 490f))
				{
					description = "How much delay would be applied before the activation of gliding ability. Set to 0 to disable dropping. Default is 10. More visible in heavier slugcats"
				},
				new OpLabel(20f, 465f, "Swallowing method", false),
				new OpKeyBinder(DiversityOptions.Switch_consumal, new Vector2(30f, 430f), new Vector2(90f, 30f), true, 0)
				{
					description = "Keycode for switching between consuming an item for fuel and swallowing it. Default is None"
				},
				new OpLabel(160f, 465f, "Biting mechanic", false),
				new OpKeyBinder(DiversityOptions.Biting, new Vector2(160f, 430f), new Vector2(90f, 30f), true, 0) { description = "Default is R" },
				new OpLabel(20f, 400f, "Bite damage", false),
				new OpFloatSlider(DiversityOptions.Bite_damage, new Vector2(160f, 392f), 434, 1)
				{
					description = "If set to 0, the SlugBase's 'maul_damage' setting is applied instead of this one"
				},
				new OpLabel(20, 370f, "Extra violence", false),
				new OpComboBox(this.Allow_biting, new Vector2(110f, 370f), 130) { description = "Allow the use of biting ability for specific slugcat(s)" },
				new OpLabel(250f, 370f, "Karma protection", false),
				new OpComboBox(this.Reinforcement_protection, new Vector2(360f, 370f), 110) { description = "Prevent hypothermia death via karma reinforcement for specific slugcat(s)" },
			});
			tabCleaner.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "Cleaner Options", true),
				new OpLabel(20, 520f, "Show fuel bulbs", false),
				new OpCheckBox(DiversityOptions.Show_Cleaner_stars, new Vector2(120f, 520f)) { description = "Show Cleaner's energy bulb display on the tail" },
				new OpLabel(170, 520f, "Special eating", false),
				new OpCheckBox(DiversityOptions.Cleaner_special_eats, new Vector2(260f, 520f)) { description = "Consume certain normally inedible objects" },
				new OpLabel(300, 520f, "Sounds", false),
				new OpCheckBox(DiversityOptions.Disgusting_sounds, new Vector2(350f, 520f)) { description = "Produce Rot sounds when consuming certain objects" },
				new OpLabel(400, 520f, "Old bulbs", false),
				new OpCheckBox(DiversityOptions.Old_Cleaner_Tail, new Vector2(460f, 520f)) { description = "Switch between old and new designs of energy bulbs, if nostalgia suddenly hit" },
				new OpLabel(20f, 490f, "Singularity Bomb fuel", false),
				new OpTextBox(DiversityOptions.SingularityFuel, new Vector2(170f, 482f), 50) { description = "From 0.0 to 10.0. Default is 4.5" },
				new OpLabel(20f, 460f, "Karma flower fuel", false),
				new OpTextBox(DiversityOptions.KarmaFlowerFuel, new Vector2(170f, 452f), 50) { description = "From 0.0 to 10.0. Default is 4.5" },
				new OpLabel(20f, 430f, "Grenade fuel", false),
				new OpTextBox (DiversityOptions.ScavengerBombFuel, new Vector2(170f, 422f), 50) { description = "From 0.0 to 10.0. Default is 2" },
				new OpLabel(20f, 400f, "FireBug Egg fuel", false),
				new OpTextBox (DiversityOptions.FireEggFuel, new Vector2(170f, 392f), 50) { description = "From 0.0 to 10.0. Default is 2.8" },
				new OpLabel(20f, 370f, "Hunter's Neuron fuel", false),
				new OpTextBox (DiversityOptions.NSHNeuronFuel, new Vector2(170f, 362f), 50) { description = "From 0.0 to 10.0. Default is 1" },
				new OpLabel(20f, 340f, "Pebbles' Neuron fuel", false),
				new OpTextBox (DiversityOptions.SSNeuronFuel, new Vector2(170f, 332f), 50) { description = "From 0.0 to 10.0. Default is 1" },
				new OpLabel(20f, 310f, "Moon's Neuron fuel", false),
				new OpTextBox (DiversityOptions.SLNeuronFuel, new Vector2(170f, 302f), 50) { description = "From 0.0 to 10.0. Default is 1" },
				new OpLabel(20f, 280f, "Flashbang fuel", false),
				new OpTextBox (DiversityOptions.FlareBombFuel, new Vector2(170f, 272f), 50) { description = "From 0.0 to 10.0. Default is 0.85" },
				new OpLabel(20f, 250f, "Lantern fuel", false),
				new OpTextBox (DiversityOptions.LanternFuel, new Vector2(170f, 242f), 50) { description = "From 0.0 to 10.0. Default is 0.75" },
				new OpLabel(20f, 220f, "Cherrybomb fuel", false),
				new OpTextBox (DiversityOptions.FirecrackerFuel, new Vector2(170f, 212f), 50) { description = "From 0.0 to 10.0. Default is 0.5" },
				new OpLabel(20f, 190f, "JellyFish fuel", false),
				new OpTextBox (DiversityOptions.JellyFishFuel, new Vector2(170f, 182f), 50) { description = "From 0.0 to 10.0. Default is 0.25" },
				new OpLabel(20f, 160f, "Rock fuel", false),
				new OpTextBox(DiversityOptions.RockFuel, new Vector2(170f, 152f), 50) { description = "From 0.0 to 10.0. Default is 0.15" },
				new OpLabel(260f, 490f, "Spore Puff gas", false),
				new OpTextBox(DiversityOptions.PuffballGas, new Vector2(370f, 482f), 50) { description = "From 0.0 to 10.0. Default is 1.25" },
				new OpLabel(260f, 460f, "Gooieduck gas", false),
				new OpTextBox(DiversityOptions.GooieDuckGas, new Vector2(370f, 452f), 50) { description = "From 0.0 to 10.0. Default is 1" },
				new OpLabel(260f, 430f, "Bubble Weed gas", false),
				new OpTextBox(DiversityOptions.BubbleGrassGas, new Vector2(370f, 422f), 50) { description = "From 0.0 to 10.0. Default is 0.35" },
				new OpLabel(260f, 400f, "Batnip gas", false),
				new OpTextBox(DiversityOptions.FlyLureGas, new Vector2(370f, 392f), 50) { description = "From 0.0 to 10.0. Default is 0.15" },
				new OpLabel(260f, 370f, "Slime Mold gas", false),
				new OpTextBox(DiversityOptions.SlimeMoldGas, new Vector2(370f, 362f), 50) { description = "From 0.0 to 10.0. Default is 0.25" },
				new OpLabel(260f, 340f, "Glow Weed gas", false),
				new OpTextBox(DiversityOptions.GlowWeedGas, new Vector2(370f, 332f), 50) { description = "From 0.0 to 10.0. Default is 0.25" },
				new OpLabel(20f, 130f, "Electro HUD", false),
				new OpCheckBox(DiversityOptions.Electro_HUD, new Vector2(120f, 130f))
				{
					description = "Show the HUD displaying electric charges. This was made for easier charge readability"
				},
				new OpLabel(20f, 100f, "Electro HUD threshold", false),
				new OpFloatSlider(DiversityOptions.Electro_HUD_Threshold, new Vector2(160f, 92f), 434, 1)
				{
					description = "How many charges should Cleaner have for the HUD to show up. Default is 0.15"
				},
				new OpLabel(20f, 70f, "Deadly gas emission", false),
				new OpKeyBinder(DiversityOptions.Emit_gas, new Vector2(30f, 30f), new Vector2(90f, 30f), true, 0) { description = "Default is X" },
				new OpLabel(175f, 70f, "Gas boost", false),
				new OpKeyBinder(DiversityOptions.Boost, new Vector2(160f, 30f), new Vector2(90f, 30f), true, 0) { description = "Default is Z" },
			});
			tabDescendant.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "Descendant Options", true),
				new OpLabel(20f, 520f, "Mushroom coldness", false),
				new OpFloatSlider(DiversityOptions.MushroomRec, new Vector2(170f, 514f), 424, 1)
				{
					description = "How much cold mushroom aftereffect gives when eaten. From 0.0 to 5.0. Default is 0.5"
				},
				new OpLabel(20f, 490f, "Glow Weed coldness", false),
				new OpFloatSlider(DiversityOptions.GlowWeedRec, new Vector2(170f, 484f), 424, 1)
				{
					description = "How much cold glow weed gives when eaten. From 0.0 to 5.0. Default is 0.2"
				},
				new OpLabel(20f, 460f, "Bubble Fruit coldness", false),
				new OpFloatSlider(DiversityOptions.WaterNutRec, new Vector2(170f, 454f), 424, 1)
				{
					description = "How much cold bubble fruit gives when eaten. From 0.0 to 5.0. Default is 0.1"
				},
				new OpLabel(20f, 430f, "Slime Mold coldness", false),
				new OpFloatSlider(DiversityOptions.SlimeMoldRec, new Vector2(170f, 424f), 424, 1)
				{
					description = "How much cold slime mold gives when eaten. From 0.0 to 5.0. Default is 0.05"
				},
				new OpLabel(20f, 400f, "Cherrybomb fuel", false),
				new OpFloatSlider(DiversityOptions.FireCrackerRec, new Vector2(170f, 394f), 424, 1) { description = "From 0.0 to 5.0. Default is 0.5" },
				new OpLabel(20f, 370f, "Cherrybomb warmth", false),
				new OpFloatSlider(DiversityOptions.FireCrackerHeat, new Vector2(170f, 364f), 424, 1)
				{
					description = "How much warmth cherrybomb gives when eaten. From -5.0 to 0.0. Default is -0.3"
				},
				new OpLabel(20f, 340f, "Grenade fuel", false),
				new OpFloatSlider(DiversityOptions.ScavengerBombRec, new Vector2(170f, 334f), 424, 1) { description = "From 0.0 to 5.0. Default is 1" },
				new OpLabel(20f, 310f, "Grenade warmth", false),
				new OpFloatSlider(DiversityOptions.ScavengerBombHeat, new Vector2(170f, 304f), 424, 1)
				{
					description = "How much warmth grenade gives when eaten. From -5.0 to 0.0. Default is -0.4"
				},
				new OpLabel(20f, 280f, "Flashbang fuel", false),
				new OpFloatSlider(DiversityOptions.FlareBombRec, new Vector2(170f, 274f), 424, 1) { description = "From 0.0 to 5.0. Default is 1" },
				new OpLabel(20f, 250f, "Lantern fuel", false),
				new OpFloatSlider(DiversityOptions.LanternRec, new Vector2(170f, 244f), 424, 1) { description = "From 0.0 to 5.0. Default is 0.5" },
				new OpLabel(20f, 220f, "Singularity fuel", false),
				new OpFloatSlider(DiversityOptions.SingularityBombRec, new Vector2(170f, 214f), 424, 1) { description = "From 0.0 to 5.0. Default is 5" },
			});
			tabMartyr.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "Martyr Options", true),
				new OpLabel(60f, 520f, "Freezing ability", false),
				new OpCheckBox(DiversityOptions.Freezing, new Vector2(20f, 516f))
				{
					description = "Allow max-karma Martyr to freeze and disarm weapons, stun creatures, and damage electric creatures"
				},
				new OpLabel(230f, 520f, "Attunement", false),
				new OpCheckBox(DiversityOptions.Attunement, new Vector2(190f, 516f)) { description = "Allow max-karma Martyr to become attuned for a short amount of time" },
				new OpLabel(390f, 520f, "Void Space", false),
				new OpCheckBox(DiversityOptions.Voiding, new Vector2(350f, 516f)) { description = "Allow max-karma Martyr to enter Void Space for a short amount of time" },
				new OpLabel(60f, 490f, "Light aura", false),
				new OpCheckBox(DiversityOptions.Glow_body, new Vector2(20f, 486f)) { description = "Enable high-karma, passive glow similar to Neuron glow" },
				new OpLabel(230f, 490f, "Void halo", false),
				new OpCheckBox(DiversityOptions.Glow_halo, new Vector2(190f, 486f)) { description = "Enable max-karma, Void Spawn-like glow atop Martyr's head" },
				new OpLabel(new Vector2(250f, 430f), new Vector2(100f, 20f), "~ Attunement duration on different karma levels ~", FLabelAlignment.Center),
				new OpImage(new Vector2(20f, 400f), "karma1custom"),
				new OpDragger(DiversityOptions.First_karma_attunement, new Vector2(17f, 370f)) { description = "Duration of first-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(60f, 400f), "karma2custom"),
				new OpDragger(DiversityOptions.Second_karma_attunement, new Vector2(57f, 370f)) { description = "Duration of second-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(100f, 400f), "karma3custom"),
				new OpDragger(DiversityOptions.Third_karma_attunement, new Vector2(97f, 370f)) { description = "Duration of third-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(140f, 400f), "karma4custom"),
				new OpDragger(DiversityOptions.Fourth_karma_attunement, new Vector2(137f, 370f)) { description = "Duration of fourth-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(180f, 400f), "karma5custom"),
				new OpDragger(DiversityOptions.Fifth_karma_attunement, new Vector2(177f, 370f)) { description = "Duration of fifth-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(220f, 400f), "karma6custom"),
				new OpDragger(DiversityOptions.Sixth_karma_attunement, new Vector2(217f, 370f)) { description = "Duration of sixth-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(260f, 400f), "karma7custom"),
				new OpDragger(DiversityOptions.Seventh_karma_attunement, new Vector2(257f, 370f)) { description = "Duration of seventh-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(300f, 400f), "karma8custom"),
				new OpDragger(DiversityOptions.Eighth_karma_attunement, new Vector2(297f, 370f)) { description = "Duration of eighth-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(340f, 400f), "karma9custom"),
				new OpDragger(DiversityOptions.Nineth_karma_attunement, new Vector2(337f, 370f)) { description = "Duration of nineth-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(380f, 400f), "karma10custom"),
				new OpDragger(DiversityOptions.Tenth_karma_attunement, new Vector2(377f, 370f)) { description = "Duration of max-karma attunement. From 0 to 500. Default is 150" },
				new OpImage(new Vector2(460f, 400f), "karmareinforcedcustom"),
				new OpDragger(DiversityOptions.Reinforced_karma_bonus, new Vector2(457f, 370f)) { description = "Bonus time that couples to the current karmic duration, gained from having active karma reinforcement. From 0 to 500. Default is 100" },
			});
			tabSparkler.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "Sparkler Options", true),
				new OpLabel(60f, 520f, "Show lights", false),
				new OpCheckBox(DiversityOptions.Show_Sparkler_lights, new Vector2(20f, 516f)) { description = "Show Sparkler's lights on cheeks and tail" },
				new OpLabel(210f, 520f, "Show quills", false),
				new OpCheckBox(DiversityOptions.Show_Sparkler_quills, new Vector2(170f, 516f)) { description = "Show Sparkler's quills on the spine instead of tentacles" },
				new OpLabel(60f, 490f, "Flashing ability", false),
				new OpCheckBox(DiversityOptions.Sparkler_flash, new Vector2(20f, 486f)) { description = "Allow Sparkler's flashing ability" },
				new OpLabel(210f, 490f, "Squirrel-jumping", false),
				new OpCheckBox(DiversityOptions.Squirelling, new Vector2(170f, 486f)) { description = "Allow Flasher to use the unbalanced but useful mechanic of stacking slide-jumps" },
				new OpLabel(60f, 460f, "No needles", false),
				new OpCheckBox(DiversityOptions.No_needles, new Vector2(20f, 456f)) { description = "Disallow Sparkler from using the small feeding needles" },
				new OpLabel(210f, 460f, "Hungry needles", false),
				new OpCheckBox(DiversityOptions.Needle_food, new Vector2(170f, 456f)) { description = "Allow Sparkler to feed using small feeding needles" },
				new OpLabel(370f, 460f, "No Recoil", false),
				new OpCheckBox(DiversityOptions.No_recoil, new Vector2(330f, 456f)) { description = "Disable the recoil from shooting needles" },
				new OpLabel(500f, 460f, "Legacy shooting", false),
				new OpCheckBox(DiversityOptions.Legacy_shooting, new Vector2(460f, 456f)) { description = "Use throw input to shoot and movement keys to aim instead of mouse-aiming" },
			});
			tabTinkerer.AddItems(new UIelement[]
			{
				new OpLabel(10f, 550f, "Tinkerer Options", true),
				new OpLabel(60f, 520f, "Allergy", false),
				new OpCheckBox(DiversityOptions.Allergy, new Vector2(20f, 516f))
				{
					description = "Allow Tinkerer's allergy to Gooiducks, Sporepuffs, and Mushrooms"
				},
			});
			tabCompatibility.AddItems(new UIelement[]
			{
				new OpRect(new Vector2(0f, 0f), new Vector2(600f, 545f)),
				new OpLabel(190f, 550f, "Extra Tweaks and funsies", true),
				new OpLabel(210f, 520f, "As suggested by the ERROR2401", false),
				new OpLabel(60f, 490f, "Never starve", false),
				new OpCheckBox(DiversityOptions.No_hunger, new Vector2(20f, 486f)) { description = "Disable Cleaner's hunger mechanic" },
				new OpLabel(230f, 490f, "Everyone starves", false),
				new OpCheckBox(DiversityOptions.Rot_consumes, new Vector2(190f, 486f)) { description = "Make all slugcats have Cleaner's hunger mechanic" },
				new OpLabel(390f, 490f, "Hunger cycles", false),
				new OpDragger(DiversityOptions.Hunger_cycles, new Vector2(350f, 486f))
				{
					description = "From which cycle the hunger mechanic above starts. 0 means it starts right away. For slugcats with downcounter of cycles, pick a number less than the cycles left to live. From 0 to 50. Default is 50"
				},
				new OpLabel(60f, 460f, "OP crafting", false),
				new OpCheckBox(DiversityOptions.OP_crafting, new Vector2(20f, 456f)) { description = "Disable consuming food pips or some fuel type upon creating an object" },
				new OpLabel(230f, 460f, "OP abilities", false),
				new OpCheckBox(DiversityOptions.OP_abilities, new Vector2(190f, 456f))
				{
					description = "Disable consuming food pips or some fuel type for Flasher, Descendant, and Cleaner abilities"
				},
				new OpLabel(60f, 430f, "Neuron assist", false),
				new OpCheckBox(DiversityOptions.Neuron_drag, new Vector2(20f, 426f)) { description = "Allow Tinkerer and Martyr to be dragged along by a neuron fly" },
				new OpLabel(60f, 400f, "Pyro Jump chaining", false),
				new OpCheckBox(DiversityOptions.Pyro_chain, new Vector2(20f, 396f)) { description = "Allow pyrojump chaining for pyrojump-capable slugcats" },
				new OpLabel(230f, 430f, "Infinite cooling", false),
				new OpCheckBox(DiversityOptions.No_overheat, new Vector2(190f, 426f)) { description = "Disable the overheating mechanic for Descendant and Cleaner" },
			});
		}

		private static Configurable<T> Bind<T>(string name, T init) => DiversityOptions.Instance.config.Bind<T>(name, init);
		private static Configurable<T> Bind<T>(string name, T init, ConfigurableInfo info) => DiversityOptions.Instance.config.Bind<T>(name, init, info);
		// General
		public static Configurable<KeyCode> Switch_consumal { get; } = DiversityOptions.Bind<KeyCode>("Switch_consumal", KeyCode.None);
		public static Configurable<KeyCode> SpecialNoWatcher { get; } = DiversityOptions.Bind<KeyCode>("Propulsive_jump", KeyCode.V);
		public static Configurable<KeyCode> Biting { get; } = DiversityOptions.Bind<KeyCode>("Biting", KeyCode.R);
		public static Configurable<bool> Rot_consumes { get; } = DiversityOptions.Bind("Rot_consumes", false);
		public static Configurable<bool> Lightweight_bonus { get; } = DiversityOptions.Bind("Lightweight_bonus", false);
		public static Configurable<float> Bite_damage { get; } = DiversityOptions.Instance.config.Bind<float>("Bite_damage", 0, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<int> Lightweight_number { get; } = DiversityOptions.Instance.config.Bind<int>("Lightweight_number", 10, new ConfigAcceptableRange<int>(0, 50));
		// Cleaner
		public static Configurable<KeyCode> Boost { get; } = DiversityOptions.Bind<KeyCode>("Boost", KeyCode.Z);
		public static Configurable<KeyCode> Emit_gas { get; } = DiversityOptions.Bind<KeyCode>("Emit_gas", KeyCode.X);
		public static Configurable<bool> Cleaner_special_eats { get; } = DiversityOptions.Bind("Cleaner_special_eats", true);
		public static Configurable<bool> Show_Cleaner_stars { get; } = DiversityOptions.Bind("Show_Cleaner_stars", true);
		public static Configurable<bool> Disgusting_sounds { get; } = DiversityOptions.Bind("Disgusting_sounds", true);
		public static Configurable<bool> Old_Cleaner_Tail { get; } = DiversityOptions.Bind("Old_Cleaner_Tail", false);
		public static Configurable<bool> Electro_HUD { get; } = DiversityOptions.Bind("Electro_HUD", true);
		public static Configurable<float> Electro_HUD_Threshold { get; } = DiversityOptions.Instance.config.Bind<float>("Electro_HUD_Threshold", 0.15f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> SingularityFuel { get; } = DiversityOptions.Instance.config.Bind<float>("SingularityFuel", 4.5f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> KarmaFlowerFuel { get; } = DiversityOptions.Instance.config.Bind<float>("KarmaFlowerFuel", 4.5f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> ScavengerBombFuel { get; } = DiversityOptions.Instance.config.Bind<float>("ScavengerBombFuel", 2f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> FireEggFuel { get; } = DiversityOptions.Instance.config.Bind<float>("FireEggFuel", 2.8f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> NSHNeuronFuel { get; } = DiversityOptions.Instance.config.Bind<float>("NSHNeuronFuel", 1f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> SSNeuronFuel { get; } = DiversityOptions.Instance.config.Bind<float>("SSNeuronFuel", 1f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> SLNeuronFuel { get; } = DiversityOptions.Instance.config.Bind<float>("SLNeuronFuel", 1f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> FlareBombFuel { get; } = DiversityOptions.Instance.config.Bind<float>("FlareBombFuel", 0.85f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> LanternFuel { get; } = DiversityOptions.Instance.config.Bind<float>("LanternFuel", 0.75f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> FirecrackerFuel { get; } = DiversityOptions.Instance.config.Bind<float>("FirecrackerFuel", 0.5f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> JellyFishFuel { get; } = DiversityOptions.Instance.config.Bind<float>("JellyFishFuel", 0.25f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> RockFuel { get; } = DiversityOptions.Instance.config.Bind<float>("RockFuel", 0.15f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> PuffballGas { get; } = DiversityOptions.Instance.config.Bind<float>("PuffballGas", 1.25f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> GooieDuckGas { get; } = DiversityOptions.Instance.config.Bind<float>("GooieDuckGas", 1f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> BubbleGrassGas { get; } = DiversityOptions.Instance.config.Bind<float>("BubbleGrassGas", 0.35f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> SlimeMoldGas { get; } = DiversityOptions.Instance.config.Bind<float>("SlimeMoldGas", 0.25f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> GlowWeedGas { get; } = DiversityOptions.Instance.config.Bind<float>("GlowWeedGas", 0.25f, new ConfigAcceptableRange<float>(0f, 10f));
		public static Configurable<float> FlyLureGas { get; } = DiversityOptions.Instance.config.Bind<float>("FlyLureGas", 0.15f, new ConfigAcceptableRange<float>(0f, 10f));
		// Descendant
		public static Configurable<float> MushroomRec { get; } = DiversityOptions.Instance.config.Bind<float>("MushroomRec", 0.5f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> GlowWeedRec { get; } = DiversityOptions.Instance.config.Bind<float>("GlowWeedRec", 0.2f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> WaterNutRec { get; } = DiversityOptions.Instance.config.Bind<float>("WaterNutRec", 0.1f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> SlimeMoldRec { get; } = DiversityOptions.Instance.config.Bind<float>("SlimeMoldRec", 0.05f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> FireCrackerHeat { get; } = DiversityOptions.Instance.config.Bind<float>("FireCrackerHeat", -0.15f, new ConfigAcceptableRange<float>(-5f, 0f));
		public static Configurable<float> ScavengerBombHeat { get; } = DiversityOptions.Instance.config.Bind<float>("ScavengerBombHeat", -0.3f, new ConfigAcceptableRange<float>(-5f, 0f));
		public static Configurable<float> SingularityBombRec { get; } = DiversityOptions.Instance.config.Bind<float>("SingularityBombRec", 5f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> ScavengerBombRec { get; } = DiversityOptions.Instance.config.Bind<float>("ScavengerBombRec", 1f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> FireCrackerRec { get; } = DiversityOptions.Instance.config.Bind<float>("FireCrackerRec", 0.5f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> FlareBombRec { get; } = DiversityOptions.Instance.config.Bind<float>("FlareBombRec", 1f, new ConfigAcceptableRange<float>(0f, 5f));
		public static Configurable<float> LanternRec { get; } = DiversityOptions.Instance.config.Bind<float>("LanternRec", 0.5f, new ConfigAcceptableRange<float>(0f, 5f));
		// Martyr
		public static Configurable<bool> Voiding { get; } = DiversityOptions.Bind("Voiding", true);
		public static Configurable<bool> Freezing { get; } = DiversityOptions.Bind("Freezing", true);
		public static Configurable<bool> Glow_body { get; } = DiversityOptions.Bind("Glow_body", true);
		public static Configurable<bool> Glow_halo { get; } = DiversityOptions.Bind("Glow_halo", true);
		public static Configurable<bool> Attunement { get; } = DiversityOptions.Bind("Attunement", true);
		public static Configurable<int> First_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("First_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Second_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Second_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Third_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Third_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Fourth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Fourth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Fifth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Fifth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Sixth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Sixth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Seventh_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Seventh_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Eighth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Eighth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Nineth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Nineth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Tenth_karma_attunement { get; } = DiversityOptions.Instance.config.Bind<int>("Tenth_karma_attunement", 150, new ConfigAcceptableRange<int>(0, 500));
		public static Configurable<int> Reinforced_karma_bonus { get; } = DiversityOptions.Instance.config.Bind<int>("Reinforced_karma_bonus", 100, new ConfigAcceptableRange<int>(0, 500));
		// Sparkler
		public static Configurable<bool> Show_Sparkler_lights { get; } = DiversityOptions.Bind("Show_Sparkler_lights", true);
		public static Configurable<bool> Show_Sparkler_quills { get; } = DiversityOptions.Bind("Show_Sparkler_quills", false);
		public static Configurable<bool> Legacy_shooting { get; } = DiversityOptions.Bind("Legacy_shooting", false);
		public static Configurable<bool> Sparkler_flash { get; } = DiversityOptions.Bind("Sparkler_flash", true);
		public static Configurable<bool> Needle_food { get; } = DiversityOptions.Bind("Needle_food", true);
		public static Configurable<bool> Squirelling { get; } = DiversityOptions.Bind("Squirelling", false);
		public static Configurable<bool> No_needles { get; } = DiversityOptions.Bind("No_needles", false);
		// Tinkerer
		public static Configurable<bool> Allergy { get; } = DiversityOptions.Bind("Allergy", true);
		// Funsies
		public static Configurable<bool> No_hunger { get; } = DiversityOptions.Bind("No_hunger", false);
		public static Configurable<bool> No_recoil { get; } = DiversityOptions.Bind("No_recoil", false);
		public static Configurable<bool> Pyro_chain { get; } = DiversityOptions.Bind("Pyro_chain", false);
		public static Configurable<bool> Neuron_drag { get; } = DiversityOptions.Bind("Neuron_drag", true);
		public static Configurable<bool> No_overheat { get; } = DiversityOptions.Bind("No_overheat", false);
		public static Configurable<bool> OP_crafting { get; } = DiversityOptions.Bind("OP_crafting", false);
		public static Configurable<bool> OP_abilities { get; } = DiversityOptions.Bind("OP_abilities", false);
		public static Configurable<int> Hunger_cycles { get; } = DiversityOptions.Instance.config.Bind<int>("Hunger_cycles", 50, new ConfigAcceptableRange<int>(0, 50));
	}
}