using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MoreSlugcats;
using System;
using System.Reflection;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
    internal static class InternalMatch
    {
        internal static int s_loc1;
        internal static int s_loc2;
        internal static ILLabel s_label;
        internal static MethodReference s_ref;
        internal static MethodInfo s_Math_Max_int_int = typeof(Math).GetMethod("Max", new Type[2]
        {
        typeof(int),
        typeof(int)
        });
        internal static MethodInfo s_Random_Range_int_int = typeof(Random).GetMethod("Range", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[2]
        {
        typeof(int),
        typeof(int)
        }, null);
        internal static MethodInfo s_Room_MiddleOfTile_Vector2 = typeof(Room).GetMethod("MiddleOfTile", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[1] { typeof(Vector2) }, null);
        internal static MethodInfo s_Room_ViewedByAnyCamera_Vector2_float = typeof(Room).GetMethod("ViewedByAnyCamera", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[2]
        {
        typeof(Vector2),
        typeof(float)
        }, null);
        internal static MethodInfo s_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type = typeof(StaticWorld).GetMethod("GetCreatureTemplate", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[1] { typeof(CreatureTemplate.Type) }, null);
        internal static MethodInfo s_string_op_Equality_string_string = typeof(string).GetMethod("op_Equality", new Type[2]
        {
        typeof(string),
        typeof(string)
        });
        internal static MethodInfo s_string_Substring_int_int = typeof(string).GetMethod("Substring", new Type[2]
        {
        typeof(int),
        typeof(int)
        });
        internal static MethodInfo s_World_GetAbstractRoom_int = typeof(World).GetMethod("GetAbstractRoom", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[1] { typeof(int) }, null);
        internal static MethodInfo s_World_GetAbstractRoom_WorldCoordinate = typeof(World).GetMethod("GetAbstractRoom", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.DefaultBinder, new Type[1] { typeof(WorldCoordinate) }, null);
        internal static Func<Instruction, bool> s_MatchAdd = MatchAdd;
        internal static Func<Instruction, bool> s_MatchBeq_Any = MatchBeq_Any;
        internal static Func<Instruction, bool> s_MatchBeq_OutLabel = MatchBeq_OutLabel;
        internal static Func<Instruction, bool> s_MatchBle_OutLabel = MatchBle_OutLabel;
        internal static Func<Instruction, bool> s_MatchBneUn_Any = MatchBneUn_Any;
        internal static Func<Instruction, bool> s_MatchBr_Any = MatchBr_Any;
        internal static Func<Instruction, bool> s_MatchBrfalse_Any = MatchBrfalse_Any;
        internal static Func<Instruction, bool> s_MatchBrfalse_OutLabel = MatchBrfalse_OutLabel;
        internal static Func<Instruction, bool> s_MatchBrtrue_OutLabel = MatchBrtrue_OutLabel;
        internal static Func<Instruction, bool> s_MatchCall_Any = MatchCall_Any;
        internal static Func<Instruction, bool> s_MatchCall_Creature_Violence = MatchCall_Creature_Violence;
        internal static Func<Instruction, bool> s_MatchCall_Math_Max_int_int = MatchCall_Math_Max_int_int;
        internal static Func<Instruction, bool> s_MatchCall_Mathf_Lerp = MatchCall_Mathf_Lerp;
        internal static Func<Instruction, bool> s_MatchCall_Mathf_Max = MatchCall_Mathf_Max;
        internal static Func<Instruction, bool> s_MatchCall_Mathf_RoundToInt = MatchCall_Mathf_RoundToInt;
        internal static Func<Instruction, bool> s_MatchCall_op_Equality_Any = MatchCall_op_Equality_Any;
        internal static Func<Instruction, bool> s_MatchCall_Random_Range_int_int = MatchCall_Random_Range_int_int;
        internal static Func<Instruction, bool> s_MatchCall_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type = MatchCall_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type;
        internal static Func<Instruction, bool> s_MatchCall_string_op_Equality_string_string = MatchCall_string_op_Equality_string_string;
        internal static Func<Instruction, bool> s_MatchCall_Vector2_op_Addition = MatchCall_Vector2_op_Addition;
        internal static Func<Instruction, bool> s_MatchCall_Vector2_op_Multiply = MatchCall_Vector2_op_Multiply;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_AbstractCreature_get_realizedCreature = MatchCallOrCallvirt_AbstractCreature_get_realizedCreature;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_AbstractRoom_AddEntity = MatchCallOrCallvirt_AbstractRoom_AddEntity;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_AbstractRoom_AttractionForCreature = MatchCallOrCallvirt_AbstractRoom_AttractionForCreature;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_AbstractWorldEntity_get_Room = MatchCallOrCallvirt_AbstractWorldEntity_get_Room;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Any = MatchCallOrCallvirt_Any;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_ArtificialIntelligence_StaticRelationship = MatchCallOrCallvirt_ArtificialIntelligence_StaticRelationship;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Centipede_get_Centiwing = MatchCallOrCallvirt_Centipede_get_Centiwing;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Centipede_get_Red = MatchCallOrCallvirt_Centipede_get_Red;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Creature_get_abstractCreature = MatchCallOrCallvirt_Creature_get_abstractCreature;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Creature_get_grasps = MatchCallOrCallvirt_Creature_get_grasps;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Creature_get_Template = MatchCallOrCallvirt_Creature_get_Template;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_CreatureTemplate_get_IsVulture = MatchCallOrCallvirt_CreatureTemplate_get_IsVulture;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_GraphicsModule_AddToContainer = MatchCallOrCallvirt_GraphicsModule_AddToContainer;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_HealthState_get_ClampedHealth = MatchCallOrCallvirt_HealthState_get_ClampedHealth;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_IconSymbol_Draw = MatchCallOrCallvirt_IconSymbol_Draw;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_LizardAI_get_lizard = MatchCallOrCallvirt_LizardAI_get_lizard;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_LizardAI_LizardSpitTracker_get_lizardAI = MatchCallOrCallvirt_LizardAI_LizardSpitTracker_get_lizardAI;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_OutRef = MatchCallOrCallvirt_OutRef;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Player_get_CanPutSpearToBack = MatchCallOrCallvirt_Player_get_CanPutSpearToBack;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_RainWorldGame_get_world = MatchCallOrCallvirt_RainWorldGame_get_world;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Room_get_abstractRoom = MatchCallOrCallvirt_Room_get_abstractRoom;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Room_MiddleOfTile_Vector2 = MatchCallOrCallvirt_Room_MiddleOfTile_Vector2;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_Room_ViewedByAnyCamera_Vector2_float = MatchCallOrCallvirt_Room_ViewedByAnyCamera_Vector2_float;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_string_get_Length = MatchCallOrCallvirt_string_get_Length;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_string_Substring_int_int = MatchCallOrCallvirt_string_Substring_int_int;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_World_get_firstRoomIndex = MatchCallOrCallvirt_World_get_firstRoomIndex;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_World_GetAbstractRoom_int = MatchCallOrCallvirt_World_GetAbstractRoom_int;
        internal static Func<Instruction, bool> s_MatchCallOrCallvirt_World_GetAbstractRoom_WorldCoordinate = MatchCallOrCallvirt_World_GetAbstractRoom_WorldCoordinate;
        internal static Func<Instruction, bool> s_MatchConvI4 = MatchConvI4;
        internal static Func<Instruction, bool> s_MatchDiv = MatchDiv;
        internal static Func<Instruction, bool> s_MatchIsinst_BigSpider = MatchIsinst_BigSpider;
        internal static Func<Instruction, bool> s_MatchIsinst_Cicada = MatchIsinst_Cicada;
        internal static Func<Instruction, bool> s_MatchIsinst_Fly = MatchIsinst_Fly;
        internal static Func<Instruction, bool> s_MatchIsinst_InsectoidCreature = MatchIsinst_InsectoidCreature;
        internal static Func<Instruction, bool> s_MatchIsinst_IPlayerEdible = MatchIsinst_IPlayerEdible;
        internal static Func<Instruction, bool> s_MatchIsinst_LizardAI_LizardTrackState = MatchIsinst_LizardAI_LizardTrackState;
        internal static Func<Instruction, bool> s_MatchIsinst_KarmaFlower = MatchIsinst_KarmaFlower;
        internal static Func<Instruction, bool> s_MatchIsinst_PuffBall = MatchIsinst_PuffBall;
        internal static Func<Instruction, bool> s_MatchLdarg_0 = MatchLdarg_0;
        internal static Func<Instruction, bool> s_MatchLdarg_1 = MatchLdarg_1;
        internal static Func<Instruction, bool> s_MatchLdarg_2 = MatchLdarg_2;
        internal static Func<Instruction, bool> s_MatchLdcI4_M1 = MatchLdcI4_M1;
        internal static Func<Instruction, bool> s_MatchLdcI4_0 = MatchLdcI4_0;
        internal static Func<Instruction, bool> s_MatchLdcI4_1 = MatchLdcI4_1;
        internal static Func<Instruction, bool> s_MatchLdcI4_4 = MatchLdcI4_4;
        internal static Func<Instruction, bool> s_MatchLdcI4_20 = MatchLdcI4_20;
        internal static Func<Instruction, bool> s_MatchLdcI4_60 = MatchLdcI4_60;
        internal static Func<Instruction, bool> s_MatchLdcR4_0_1 = MatchLdcR4_0_1;
        internal static Func<Instruction, bool> s_MatchLdcR4_0_3 = MatchLdcR4_0_3;
        internal static Func<Instruction, bool> s_MatchLdcR4_0_7 = MatchLdcR4_0_7;
        internal static Func<Instruction, bool> s_MatchLdcR4_1 = MatchLdcR4_1;
        internal static Func<Instruction, bool> s_MatchLdcR4_2 = MatchLdcR4_2;
        internal static Func<Instruction, bool> s_MatchLdcR4_2_3 = MatchLdcR4_2_3;
        internal static Func<Instruction, bool> s_MatchLdcR4_7 = MatchLdcR4_7;
        internal static Func<Instruction, bool> s_MatchLdcR4_60 = MatchLdcR4_60;
        internal static Func<Instruction, bool> s_MatchLdcR4_1000 = MatchLdcR4_1000;
        internal static Func<Instruction, bool> s_MatchLdelema_AbstractRoomNode = MatchLdelema_AbstractRoomNode;
        internal static Func<Instruction, bool> s_MatchLdelemAny_WorldCoordinate = MatchLdelemAny_WorldCoordinate;
        internal static Func<Instruction, bool> s_MatchLdelemI4 = MatchLdelemI4;
        internal static Func<Instruction, bool> s_MatchLdelemRef = MatchLdelemRef;
        internal static Func<Instruction, bool> s_MatchLdelemU1 = MatchLdelemU1;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractCreature_creatureTemplate = MatchLdfld_AbstractCreature_creatureTemplate;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractCreatureAI_parent = MatchLdfld_AbstractCreatureAI_parent;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractCreature_state = MatchLdfld_AbstractCreature_state;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractCreatureAI_world = MatchLdfld_AbstractCreatureAI_world;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractPhysicalObject_type = MatchLdfld_AbstractPhysicalObject_type;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractRoom_connections = MatchLdfld_AbstractRoom_connections;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractRoom_creatures = MatchLdfld_AbstractRoom_creatures;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractRoom_nodes = MatchLdfld_AbstractRoom_nodes;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractRoomNode_type = MatchLdfld_AbstractRoomNode_type;
        internal static Func<Instruction, bool> s_MatchLdfld_AbstractWorldEntity_world = MatchLdfld_AbstractWorldEntity_world;
        internal static Func<Instruction, bool> s_MatchLdfld_BigEel_swimSpeed = MatchLdfld_BigEel_swimSpeed;
        internal static Func<Instruction, bool> s_MatchLdfld_BigEelGraphics_eel = MatchLdfld_BigEelGraphics_eel;
        internal static Func<Instruction, bool> s_MatchLdfld_BigSpider_jumpStamina = MatchLdfld_BigSpider_jumpStamina;
        internal static Func<Instruction, bool> s_MatchLdfld_BigSpider_spitter = MatchLdfld_BigSpider_spitter;
        internal static Func<Instruction, bool> s_MatchLdfld_BigSpiderAI_bug = MatchLdfld_BigSpiderAI_bug;
        internal static Func<Instruction, bool> s_MatchLdfld_Centipede_size = MatchLdfld_Centipede_size;
        internal static Func<Instruction, bool> s_MatchLdfld_CentipedeAI_centipede = MatchLdfld_CentipedeAI_centipede;
        internal static Func<Instruction, bool> s_MatchLdfld_CentipedeGraphics_lightSource = MatchLdfld_CentipedeGraphics_lightSource;
        internal static Func<Instruction, bool> s_MatchLdfld_CollectiblesTracker_displayRegions = MatchLdfld_CollectiblesTracker_displayRegions;
        internal static Func<Instruction, bool> s_MatchLdfld_CollectiblesTracker_sprites = MatchLdfld_CollectiblesTracker_sprites;
        internal static Func<Instruction, bool> s_MatchLdfld_CreatureTemplate_type = MatchLdfld_CreatureTemplate_type;
        internal static Func<Instruction, bool> s_MatchLdfld_Creature_Grasp_grabbed = MatchLdfld_Creature_Grasp_grabbed;
        internal static Func<Instruction, bool> s_MatchLdfld_GameSession_game = MatchLdfld_GameSession_game;
        internal static Func<Instruction, bool> s_MatchLdfld_IconSymbol_IconSymbolData_critType = MatchLdfld_IconSymbol_IconSymbolData_critType;
        internal static Func<Instruction, bool> s_MatchLdfld_Leech_school = MatchLdfld_Leech_school;
        internal static Func<Instruction, bool> s_MatchLdfld_Leech_LeechSchool_prey = MatchLdfld_Leech_LeechSchool_prey;
        internal static Func<Instruction, bool> s_MatchLdfld_Leech_LeechSchool_LeechPrey_creature = MatchLdfld_Leech_LeechSchool_LeechPrey_creature;
        internal static Func<Instruction, bool> s_MatchLdfld_Lizard_animation = MatchLdfld_Lizard_animation;
        internal static Func<Instruction, bool> s_MatchLdfld_LizardAI_LizardTrackState_vultureMask = MatchLdfld_LizardAI_LizardTrackState_vultureMask;
        internal static Func<Instruction, bool> s_MatchLdfld_LizardAI_LurkTracker_lizard = MatchLdfld_LizardAI_LurkTracker_lizard;
        internal static Func<Instruction, bool> s_MatchLdfld_LizardGraphics_lizard = MatchLdfld_LizardGraphics_lizard;
        internal static Func<Instruction, bool> s_MatchLdfld_PathFinder_world = MatchLdfld_PathFinder_world;
        internal static Func<Instruction, bool> s_MatchLdfld_Player_objectInStomach = MatchLdfld_Player_objectInStomach;
        internal static Func<Instruction, bool> s_MatchLdfld_Player_swallowAndRegurgitateCounter = MatchLdfld_Player_swallowAndRegurgitateCounter;
        internal static Func<Instruction, bool> s_MatchLdfld_Player_InputPackage_jmp = MatchLdfld_Player_InputPackage_jmp;
        internal static Func<Instruction, bool> s_MatchLdfld_Player_InputPackage_thrw = MatchLdfld_Player_InputPackage_thrw;
        internal static Func<Instruction, bool> s_MatchLdfld_RelationshipTracker_DynamicRelationship_state = MatchLdfld_RelationshipTracker_DynamicRelationship_state;
        internal static Func<Instruction, bool> s_MatchLdfld_RelationshipTracker_DynamicRelationship_trackerRep = MatchLdfld_RelationshipTracker_DynamicRelationship_trackerRep;
        internal static Func<Instruction, bool> s_MatchLdfld_RoomBorderExit_type = MatchLdfld_RoomBorderExit_type;
        internal static Func<Instruction, bool> s_MatchLdfld_ScavengersWorldAI_WorldFloodFiller_nodesMatrix = MatchLdfld_ScavengersWorldAI_WorldFloodFiller_nodesMatrix;
        internal static Func<Instruction, bool> s_MatchLdfld_ScavengersWorldAI_WorldFloodFiller_world = MatchLdfld_ScavengersWorldAI_WorldFloodFiller_world;
        internal static Func<Instruction, bool> s_MatchLdfld_ShortcutHandler_Vessel_creature = MatchLdfld_ShortcutHandler_Vessel_creature;
        internal static Func<Instruction, bool> s_MatchLdfld_Tracker_CreatureRepresentation_representedCreature = MatchLdfld_Tracker_CreatureRepresentation_representedCreature;
        internal static Func<Instruction, bool> s_MatchLdfld_UpdatableAndDeletable_room = MatchLdfld_UpdatableAndDeletable_room;
        internal static Func<Instruction, bool> s_MatchLdfld_World_seaAccessNodes = MatchLdfld_World_seaAccessNodes;
        internal static Func<Instruction, bool> s_MatchLdfld_WorldCoordinate_abstractNode = MatchLdfld_WorldCoordinate_abstractNode;
        internal static Func<Instruction, bool> s_MatchLdfld_WorldCoordinate_room = MatchLdfld_WorldCoordinate_room;
        internal static Func<Instruction, bool> s_MatchLdfld_YellowAI_lizard = MatchLdfld_YellowAI_lizard;
        internal static Func<Instruction, bool> s_MatchLdflda_Creature_inputWithDiagonals = MatchLdflda_Creature_inputWithDiagonals;
        internal static Func<Instruction, bool> s_MatchLdflda_Creature_lastInputWithDiagonals = MatchLdflda_Creature_lastInputWithDiagonals;
        internal static Func<Instruction, bool> s_MatchLdlen = MatchLdlen;
        internal static Func<Instruction, bool> s_MatchLdloc_Any = MatchLdloc_Any;
        internal static Func<Instruction, bool> s_MatchLdloc_InLoc1 = MatchLdloc_InLoc1;
        internal static Func<Instruction, bool> s_MatchLdloc_InLoc2 = MatchLdloc_InLoc2;
        internal static Func<Instruction, bool> s_MatchLdloc_OutLoc1 = MatchLdloc_OutLoc1;
        internal static Func<Instruction, bool> s_MatchLdloc_OutLoc2 = MatchLdloc_OutLoc2;
        internal static Func<Instruction, bool> s_MatchLdnull = MatchLdnull;
        internal static Func<Instruction, bool> s_MatchLdsfld_AbstractPhysicalObject_AbstractObjectType_JellyFish = MatchLdsfld_AbstractPhysicalObject_AbstractObjectType_JellyFish;
        internal static Func<Instruction, bool> s_MatchLdsfld_AbstractRoom_CreatureRoomAttraction_Forbidden = MatchLdsfld_AbstractRoom_CreatureRoomAttraction_Forbidden;
        internal static Func<Instruction, bool> s_MatchLdsfld_AbstractRoomNode_Type_SeaExit = MatchLdsfld_AbstractRoomNode_Type_SeaExit;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_BigEel = MatchLdsfld_CreatureTemplate_Type_BigEel;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_BigSpider = MatchLdsfld_CreatureTemplate_Type_BigSpider;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_BlackLizard = MatchLdsfld_CreatureTemplate_Type_BlackLizard;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_CyanLizard = MatchLdsfld_CreatureTemplate_Type_CyanLizard;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Leech = MatchLdsfld_CreatureTemplate_Type_Leech;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_MirosBird = MatchLdsfld_CreatureTemplate_Type_MirosBird;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Overseer = MatchLdsfld_CreatureTemplate_Type_Overseer;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_PoleMimic = MatchLdsfld_CreatureTemplate_Type_PoleMimic;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Salamander = MatchLdsfld_CreatureTemplate_Type_Salamander;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Slugcat = MatchLdsfld_CreatureTemplate_Type_Slugcat;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Snail = MatchLdsfld_CreatureTemplate_Type_Snail;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_SpitterSpider = MatchLdsfld_CreatureTemplate_Type_SpitterSpider;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_Vulture = MatchLdsfld_CreatureTemplate_Type_Vulture;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_WhiteLizard = MatchLdsfld_CreatureTemplate_Type_WhiteLizard;
        internal static Func<Instruction, bool> s_MatchLdsfld_CreatureTemplate_Type_YellowLizard = MatchLdsfld_CreatureTemplate_Type_YellowLizard;
        internal static Func<Instruction, bool> s_MatchLdsfld_Lizard_Animation_Spit = MatchLdsfld_Lizard_Animation_Spit;
        internal static Func<Instruction, bool> s_MatchLdsfld_ModManager_MMF = MatchLdsfld_ModManager_MMF;
        internal static Func<Instruction, bool> s_MatchLdsfld_ModManager_MSC = MatchLdsfld_ModManager_MSC;
        internal static Func<Instruction, bool> s_MatchLdsfld_RainWorld_ShadPropLeviathanColorA = MatchLdsfld_RainWorld_ShadPropLeviathanColorA;
        internal static Func<Instruction, bool> s_MatchLdsfld_RainWorld_ShadPropLeviathanColorB = MatchLdsfld_RainWorld_ShadPropLeviathanColorB;
        internal static Func<Instruction, bool> s_MatchLdsfld_RainWorld_ShadPropLeviathanColorHead = MatchLdsfld_RainWorld_ShadPropLeviathanColorHead;
        internal static Func<Instruction, bool> s_MatchLdsfld_SoundID_Egg_Bug_Scurry = MatchLdsfld_SoundID_Egg_Bug_Scurry;
        internal static Func<Instruction, bool> s_MatchLdsfld_SoundID_Leviathan_Bite = MatchLdsfld_SoundID_Leviathan_Bite;
        internal static Func<Instruction, bool> s_MatchLdstr__txt = MatchLdstr__txt;
        internal static Func<Instruction, bool> s_MatchMul = MatchMul;
        internal static Func<Instruction, bool> s_MatchNewarr_BodyChunk = MatchNewarr_BodyChunk;
        internal static Func<Instruction, bool> s_MatchNewarr_TailSegment = MatchNewarr_TailSegment;
        internal static Func<Instruction, bool> s_MatchNewarr_PhysicalObject_BodyChunkConnection = MatchNewarr_PhysicalObject_BodyChunkConnection;
        internal static Func<Instruction, bool> s_MatchNewobj_AbstractCreature = MatchNewobj_AbstractCreature;
        internal static Func<Instruction, bool> s_MatchNewobj_BodyChunk = MatchNewobj_BodyChunk;
        internal static Func<Instruction, bool> s_MatchNewobj_CentipedeShell = MatchNewobj_CentipedeShell;
        internal static Func<Instruction, bool> s_MatchNewobj_Color = MatchNewobj_Color;
        internal static Func<Instruction, bool> s_MatchNewobj_DaddyBubble = MatchNewobj_DaddyBubble;
        internal static Func<Instruction, bool> s_MatchNewobj_DaddyRipple = MatchNewobj_DaddyRipple;
        internal static Func<Instruction, bool> s_MatchRet = MatchRet;
        internal static Func<Instruction, bool> s_MatchStfld_BigEelGraphics_tailSwim = MatchStfld_BigEelGraphics_tailSwim;
        internal static Func<Instruction, bool> s_MatchStfld_BodyChunk_vel = MatchStfld_BodyChunk_vel;
        internal static Func<Instruction, bool> s_MatchStfld_CentipedeAI_annoyingCollisions = MatchStfld_CentipedeAI_annoyingCollisions;
        internal static Func<Instruction, bool> s_MatchStfld_CentipedeAI_excitement = MatchStfld_CentipedeAI_excitement;
        internal static Func<Instruction, bool> s_MatchStfld_CreatureState_meatLeft = MatchStfld_CreatureState_meatLeft;
        internal static Func<Instruction, bool> s_MatchStfld_LizardAI_LizardTrackState_vultureMask = MatchStfld_LizardAI_LizardTrackState_vultureMask;
        internal static Func<Instruction, bool> s_MatchStfld_NoiseTracker_hearingSkill = MatchStfld_NoiseTracker_hearingSkill;
        internal static Func<Instruction, bool> s_MatchStfld_YellowAI_commFlicker = MatchStfld_YellowAI_commFlicker;
        internal static Func<Instruction, bool> s_MatchStloc_Any = MatchStloc_Any;
        internal static Func<Instruction, bool> s_MatchStloc_InLoc1 = MatchStloc_InLoc1;
        internal static Func<Instruction, bool> s_MatchStloc_OutLoc1 = MatchStloc_OutLoc1;
        internal static Func<Instruction, bool> s_MatchStloc_OutLoc2 = MatchStloc_OutLoc2;
        internal static Func<Instruction, bool> s_MatchSub = MatchSub;
        internal static void Dispose()
        {
            s_label = null;
            s_ref = null;
            s_Math_Max_int_int = null;
            s_Random_Range_int_int = null;
            s_Room_MiddleOfTile_Vector2 = null;
            s_Room_ViewedByAnyCamera_Vector2_float = null;
            s_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type = null;
            s_string_op_Equality_string_string = null;
            s_string_Substring_int_int = null;
            s_World_GetAbstractRoom_int = null;
            s_World_GetAbstractRoom_WorldCoordinate = null;
            s_MatchAdd = null;
            s_MatchBeq_Any = null;
            s_MatchBeq_OutLabel = null;
            s_MatchBle_OutLabel = null;
            s_MatchBneUn_Any = null;
            s_MatchBr_Any = null;
            s_MatchBrfalse_Any = null;
            s_MatchBrfalse_OutLabel = null;
            s_MatchBrtrue_OutLabel = null;
            s_MatchCall_Any = null;
            s_MatchCall_Creature_Violence = null;
            s_MatchCall_Math_Max_int_int = null;
            s_MatchCall_Mathf_Lerp = null;
            s_MatchCall_Mathf_Max = null;
            s_MatchCall_Mathf_RoundToInt = null;
            s_MatchCall_op_Equality_Any = null;
            s_MatchCall_Random_Range_int_int = null;
            s_MatchCall_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type = null;
            s_MatchCall_string_op_Equality_string_string = null;
            s_MatchCall_Vector2_op_Addition = null;
            s_MatchCall_Vector2_op_Multiply = null;
            s_MatchCallOrCallvirt_AbstractCreature_get_realizedCreature = null;
            s_MatchCallOrCallvirt_AbstractRoom_AddEntity = null;
            s_MatchCallOrCallvirt_AbstractRoom_AttractionForCreature = null;
            s_MatchCallOrCallvirt_AbstractWorldEntity_get_Room = null;
            s_MatchCallOrCallvirt_Any = null;
            s_MatchCallOrCallvirt_ArtificialIntelligence_StaticRelationship = null;
            s_MatchCallOrCallvirt_Centipede_get_Centiwing = null;
            s_MatchCallOrCallvirt_Centipede_get_Red = null;
            s_MatchCallOrCallvirt_Creature_get_abstractCreature = null;
            s_MatchCallOrCallvirt_Creature_get_grasps = null;
            s_MatchCallOrCallvirt_Creature_get_Template = null;
            s_MatchCallOrCallvirt_CreatureTemplate_get_IsVulture = null;
            s_MatchCallOrCallvirt_GraphicsModule_AddToContainer = null;
            s_MatchCallOrCallvirt_HealthState_get_ClampedHealth = null;
            s_MatchCallOrCallvirt_IconSymbol_Draw = null;
            s_MatchCallOrCallvirt_LizardAI_get_lizard = null;
            s_MatchCallOrCallvirt_LizardAI_LizardSpitTracker_get_lizardAI = null;
            s_MatchCallOrCallvirt_OutRef = null;
            s_MatchCallOrCallvirt_Player_get_CanPutSpearToBack = null;
            s_MatchCallOrCallvirt_RainWorldGame_get_world = null;
            s_MatchCallOrCallvirt_Room_get_abstractRoom = null;
            s_MatchCallOrCallvirt_Room_MiddleOfTile_Vector2 = null;
            s_MatchCallOrCallvirt_Room_ViewedByAnyCamera_Vector2_float = null;
            s_MatchCallOrCallvirt_string_get_Length = null;
            s_MatchCallOrCallvirt_string_Substring_int_int = null;
            s_MatchCallOrCallvirt_World_get_firstRoomIndex = null;
            s_MatchCallOrCallvirt_World_GetAbstractRoom_int = null;
            s_MatchCallOrCallvirt_World_GetAbstractRoom_WorldCoordinate = null;
            s_MatchConvI4 = null;
            s_MatchDiv = null;
            s_MatchIsinst_BigSpider = null;
            s_MatchIsinst_Cicada = null;
            s_MatchIsinst_Fly = null;
            s_MatchIsinst_InsectoidCreature = null;
            s_MatchIsinst_IPlayerEdible = null;
            s_MatchIsinst_LizardAI_LizardTrackState = null;
            s_MatchIsinst_KarmaFlower = null;
            s_MatchIsinst_PuffBall = null;
            s_MatchLdarg_0 = null;
            s_MatchLdarg_1 = null;
            s_MatchLdarg_2 = null;
            s_MatchLdcI4_M1 = null;
            s_MatchLdcI4_0 = null;
            s_MatchLdcI4_1 = null;
            s_MatchLdcI4_4 = null;
            s_MatchLdcI4_20 = null;
            s_MatchLdcI4_60 = null;
            s_MatchLdcR4_0_1 = null;
            s_MatchLdcR4_0_3 = null;
            s_MatchLdcR4_0_7 = null;
            s_MatchLdcR4_1 = null;
            s_MatchLdcR4_2 = null;
            s_MatchLdcR4_2_3 = null;
            s_MatchLdcR4_7 = null;
            s_MatchLdcR4_60 = null;
            s_MatchLdcR4_1000 = null;
            s_MatchLdelema_AbstractRoomNode = null;
            s_MatchLdelemAny_WorldCoordinate = null;
            s_MatchLdelemI4 = null;
            s_MatchLdelemRef = null;
            s_MatchLdelemU1 = null;
            s_MatchLdfld_AbstractCreature_creatureTemplate = null;
            s_MatchLdfld_AbstractCreatureAI_parent = null;
            s_MatchLdfld_AbstractCreature_state = null;
            s_MatchLdfld_AbstractCreatureAI_world = null;
            s_MatchLdfld_AbstractPhysicalObject_type = null;
            s_MatchLdfld_AbstractRoom_connections = null;
            s_MatchLdfld_AbstractRoom_creatures = null;
            s_MatchLdfld_AbstractRoom_nodes = null;
            s_MatchLdfld_AbstractRoomNode_type = null;
            s_MatchLdfld_AbstractWorldEntity_world = null;
            s_MatchLdfld_BigEel_swimSpeed = null;
            s_MatchLdfld_BigEelGraphics_eel = null;
            s_MatchLdfld_BigSpider_jumpStamina = null;
            s_MatchLdfld_BigSpider_spitter = null;
            s_MatchLdfld_BigSpiderAI_bug = null;
            s_MatchLdfld_Centipede_size = null;
            s_MatchLdfld_CentipedeAI_centipede = null;
            s_MatchLdfld_CentipedeGraphics_lightSource = null;
            s_MatchLdfld_CollectiblesTracker_displayRegions = null;
            s_MatchLdfld_CollectiblesTracker_sprites = null;
            s_MatchLdfld_CreatureTemplate_type = null;
            s_MatchLdfld_Creature_Grasp_grabbed = null;
            s_MatchLdfld_GameSession_game = null;
            s_MatchLdfld_IconSymbol_IconSymbolData_critType = null;
            s_MatchLdfld_Leech_school = null;
            s_MatchLdfld_Leech_LeechSchool_prey = null;
            s_MatchLdfld_Leech_LeechSchool_LeechPrey_creature = null;
            s_MatchLdfld_Lizard_animation = null;
            s_MatchLdfld_LizardAI_LizardTrackState_vultureMask = null;
            s_MatchLdfld_LizardAI_LurkTracker_lizard = null;
            s_MatchLdfld_LizardGraphics_lizard = null;
            s_MatchLdfld_PathFinder_world = null;
            s_MatchLdfld_Player_objectInStomach = null;
            s_MatchLdfld_Player_swallowAndRegurgitateCounter = null;
            s_MatchLdfld_Player_InputPackage_jmp = null;
            s_MatchLdfld_Player_InputPackage_thrw = null;
            s_MatchLdfld_RelationshipTracker_DynamicRelationship_state = null;
            s_MatchLdfld_RelationshipTracker_DynamicRelationship_trackerRep = null;
            s_MatchLdfld_RoomBorderExit_type = null;
            s_MatchLdfld_ScavengersWorldAI_WorldFloodFiller_nodesMatrix = null;
            s_MatchLdfld_ScavengersWorldAI_WorldFloodFiller_world = null;
            s_MatchLdfld_ShortcutHandler_Vessel_creature = null;
            s_MatchLdfld_Tracker_CreatureRepresentation_representedCreature = null;
            s_MatchLdfld_UpdatableAndDeletable_room = null;
            s_MatchLdfld_World_seaAccessNodes = null;
            s_MatchLdfld_WorldCoordinate_abstractNode = null;
            s_MatchLdfld_WorldCoordinate_room = null;
            s_MatchLdfld_YellowAI_lizard = null;
            s_MatchLdflda_Creature_inputWithDiagonals = null;
            s_MatchLdflda_Creature_lastInputWithDiagonals = null;
            s_MatchLdlen = null;
            s_MatchLdloc_Any = null;
            s_MatchLdloc_InLoc1 = null;
            s_MatchLdloc_InLoc2 = null;
            s_MatchLdloc_OutLoc1 = null;
            s_MatchLdloc_OutLoc2 = null;
            s_MatchLdnull = null;
            s_MatchLdsfld_AbstractPhysicalObject_AbstractObjectType_JellyFish = null;
            s_MatchLdsfld_AbstractRoom_CreatureRoomAttraction_Forbidden = null;
            s_MatchLdsfld_AbstractRoomNode_Type_SeaExit = null;
            s_MatchLdsfld_CreatureTemplate_Type_BigEel = null;
            s_MatchLdsfld_CreatureTemplate_Type_BigSpider = null;
            s_MatchLdsfld_CreatureTemplate_Type_BlackLizard = null;
            s_MatchLdsfld_CreatureTemplate_Type_CyanLizard = null;
            s_MatchLdsfld_CreatureTemplate_Type_Leech = null;
            s_MatchLdsfld_CreatureTemplate_Type_MirosBird = null;
            s_MatchLdsfld_CreatureTemplate_Type_Overseer = null;
            s_MatchLdsfld_CreatureTemplate_Type_PoleMimic = null;
            s_MatchLdsfld_CreatureTemplate_Type_Salamander = null;
            s_MatchLdsfld_CreatureTemplate_Type_Slugcat = null;
            s_MatchLdsfld_CreatureTemplate_Type_Snail = null;
            s_MatchLdsfld_CreatureTemplate_Type_SpitterSpider = null;
            s_MatchLdsfld_CreatureTemplate_Type_Vulture = null;
            s_MatchLdsfld_CreatureTemplate_Type_WhiteLizard = null;
            s_MatchLdsfld_CreatureTemplate_Type_YellowLizard = null;
            s_MatchLdsfld_Lizard_Animation_Spit = null;
            s_MatchLdsfld_ModManager_MMF = null;
            s_MatchLdsfld_ModManager_MSC = null;
            s_MatchLdsfld_RainWorld_ShadPropLeviathanColorA = null;
            s_MatchLdsfld_RainWorld_ShadPropLeviathanColorB = null;
            s_MatchLdsfld_RainWorld_ShadPropLeviathanColorHead = null;
            s_MatchLdsfld_SoundID_Egg_Bug_Scurry = null;
            s_MatchLdsfld_SoundID_Leviathan_Bite = null;
            s_MatchLdstr__txt = null;
            s_MatchMul = null;
            s_MatchNewarr_BodyChunk = null;
            s_MatchNewarr_TailSegment = null;
            s_MatchNewarr_PhysicalObject_BodyChunkConnection = null;
            s_MatchNewobj_AbstractCreature = null;
            s_MatchNewobj_BodyChunk = null;
            s_MatchNewobj_CentipedeShell = null;
            s_MatchNewobj_Color = null;
            s_MatchNewobj_DaddyBubble = null;
            s_MatchNewobj_DaddyRipple = null;
            s_MatchRet = null;
            s_MatchStfld_BigEelGraphics_tailSwim = null;
            s_MatchStfld_BodyChunk_vel = null;
            s_MatchStfld_CentipedeAI_annoyingCollisions = null;
            s_MatchStfld_CentipedeAI_excitement = null;
            s_MatchStfld_CreatureState_meatLeft = null;
            s_MatchStfld_LizardAI_LizardTrackState_vultureMask = null;
            s_MatchStfld_NoiseTracker_hearingSkill = null;
            s_MatchStfld_YellowAI_commFlicker = null;
            s_MatchStloc_Any = null;
            s_MatchStloc_InLoc1 = null;
            s_MatchStloc_OutLoc1 = null;
            s_MatchStloc_OutLoc2 = null;
            s_MatchSub = null;
        }
        internal static bool MatchAdd(Instruction x)
        {
            return ILPatternMatchingExt.MatchAdd(x);
        }
        internal static bool MatchBeq_Any(Instruction x)
        {
            ILLabel illabel;
            return x.MatchBeq(out illabel);
        }
        internal static bool MatchBeq_OutLabel(Instruction x)
        {
            return x.MatchBeq(out InternalMatch.s_label);
        }
        internal static bool MatchBle_OutLabel(Instruction x)
        {
            return x.MatchBle(out InternalMatch.s_label);
        }
        internal static bool MatchBneUn_Any(Instruction x)
        {
            ILLabel illabel;
            return x.MatchBneUn(out illabel);
        }
        internal static bool MatchBr_Any(Instruction x)
        {
            ILLabel illabel;
            return x.MatchBr(out illabel);
        }
        internal static bool MatchBrfalse_Any(Instruction x)
        {
            ILLabel illabel;
            return x.MatchBrfalse(out illabel);
        }
        internal static bool MatchBrfalse_OutLabel(Instruction x)
        {
            return x.MatchBrfalse(out InternalMatch.s_label);
        }
        internal static bool MatchBrtrue_OutLabel(Instruction x)
        {
            return x.MatchBrtrue(out InternalMatch.s_label);
        }
        internal static bool MatchCall_Any(Instruction x)
        {
            MethodReference methodReference;
            return x.MatchCall(out methodReference);
        }
        internal static bool MatchCall_Creature_Violence(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Creature>(x, "Violence");
        }
        internal static bool MatchCall_Math_Max_int_int(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall(x, (MethodBase)s_Math_Max_int_int);
        }
        internal static bool MatchCall_Mathf_Lerp(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Mathf>(x, "Lerp");
        }
        internal static bool MatchCall_Mathf_Max(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Mathf>(x, "Max");
        }
        internal static bool MatchCall_Mathf_RoundToInt(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Mathf>(x, "RoundToInt");
        }
        internal static bool MatchCall_op_Equality_Any(Instruction x)
        {
            //IL_0001: Unknown result type (might be due to invalid IL or missing references)
            //IL_0006: Unknown result type (might be due to invalid IL or missing references)
            if (x.OpCode == OpCodes.Call)
            {
                object operand = x.Operand;
                MethodReference val = (MethodReference)((operand is MethodReference) ? operand : null);
                if (val != null)
                {
                    return ((MemberReference)val).Name.Contains("op_Equality");
                }
            }
            return false;
        }
        internal static bool MatchCall_Random_Range_int_int(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall(x, (MethodBase)s_Random_Range_int_int);
        }
        internal static bool MatchCall_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall(x, (MethodBase)s_StaticWorld_GetCreatureTemplate_CreatureTemplate_Type);
        }
        internal static bool MatchCall_string_op_Equality_string_string(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall(x, (MethodBase)s_string_op_Equality_string_string);
        }
        internal static bool MatchCall_Vector2_op_Addition(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Vector2>(x, "op_Addition");
        }
        internal static bool MatchCall_Vector2_op_Multiply(Instruction x)
        {
            return ILPatternMatchingExt.MatchCall<Vector2>(x, "op_Multiply");
        }
        internal static bool MatchCallOrCallvirt_AbstractCreature_get_realizedCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<AbstractCreature>(x, "get_realizedCreature");
        }
        internal static bool MatchCallOrCallvirt_AbstractRoom_AddEntity(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<AbstractRoom>(x, "AddEntity");
        }
        internal static bool MatchCallOrCallvirt_AbstractRoom_AttractionForCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<AbstractRoom>(x, "AttractionForCreature");
        }
        internal static bool MatchCallOrCallvirt_AbstractWorldEntity_get_Room(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<AbstractWorldEntity>(x, "get_Room");
        }
        internal static bool MatchCallOrCallvirt_Any(Instruction x)
        {
            MethodReference methodReference;
            return x.MatchCallOrCallvirt(out methodReference);
        }
        internal static bool MatchCallOrCallvirt_ArtificialIntelligence_StaticRelationship(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<ArtificialIntelligence>(x, "StaticRelationship");
        }
        internal static bool MatchCallOrCallvirt_Centipede_get_Centiwing(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Centipede>(x, "get_Centiwing");
        }
        internal static bool MatchCallOrCallvirt_Centipede_get_Red(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Centipede>(x, "get_Red");
        }
        internal static bool MatchCallOrCallvirt_Creature_get_abstractCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Creature>(x, "get_abstractCreature");
        }
        internal static bool MatchCallOrCallvirt_Creature_get_grasps(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Creature>(x, "get_grasps");
        }
        internal static bool MatchCallOrCallvirt_Creature_get_Template(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Creature>(x, "get_Template");
        }
        internal static bool MatchCallOrCallvirt_CreatureTemplate_get_IsVulture(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<CreatureTemplate>(x, "get_IsVulture");
        }
        internal static bool MatchCallOrCallvirt_GraphicsModule_AddToContainer(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<GraphicsModule>(x, "AddToContainer");
        }
        internal static bool MatchCallOrCallvirt_HealthState_get_ClampedHealth(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<HealthState>(x, "get_ClampedHealth");
        }
        internal static bool MatchCallOrCallvirt_IconSymbol_Draw(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<IconSymbol>(x, "Draw");
        }
        internal static bool MatchCallOrCallvirt_LizardAI_get_lizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<LizardAI>(x, "get_lizard");
        }
        internal static bool MatchCallOrCallvirt_LizardAI_LizardSpitTracker_get_lizardAI(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<LizardAI.LizardSpitTracker>(x, "get_lizardAI");
        }
        internal static bool MatchCallOrCallvirt_OutRef(Instruction x)
        {
            return x.MatchCallOrCallvirt(out InternalMatch.s_ref);
        }
        internal static bool MatchCallOrCallvirt_Player_get_CanPutSpearToBack(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Player>(x, "get_CanPutSpearToBack");
        }
        internal static bool MatchCallOrCallvirt_RainWorldGame_get_world(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<RainWorldGame>(x, "get_world");
        }
        internal static bool MatchCallOrCallvirt_Room_get_abstractRoom(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<Room>(x, "get_abstractRoom");
        }
        internal static bool MatchCallOrCallvirt_Room_MiddleOfTile_Vector2(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt(x, (MethodBase)s_Room_MiddleOfTile_Vector2);
        }
        internal static bool MatchCallOrCallvirt_Room_ViewedByAnyCamera_Vector2_float(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt(x, (MethodBase)s_Room_ViewedByAnyCamera_Vector2_float);
        }
        internal static bool MatchCallOrCallvirt_string_get_Length(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<string>(x, "get_Length");
        }
        internal static bool MatchCallOrCallvirt_string_Substring_int_int(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt(x, (MethodBase)s_string_Substring_int_int);
        }
        internal static bool MatchCallOrCallvirt_World_get_firstRoomIndex(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt<World>(x, "get_firstRoomIndex");
        }
        internal static bool MatchCallOrCallvirt_World_GetAbstractRoom_int(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt(x, (MethodBase)s_World_GetAbstractRoom_int);
        }
        internal static bool MatchCallOrCallvirt_World_GetAbstractRoom_WorldCoordinate(Instruction x)
        {
            return ILPatternMatchingExt.MatchCallOrCallvirt(x, (MethodBase)s_World_GetAbstractRoom_WorldCoordinate);
        }
        internal static bool MatchConvI4(Instruction x)
        {
            return ILPatternMatchingExt.MatchConvI4(x);
        }
        internal static bool MatchDiv(Instruction x)
        {
            return ILPatternMatchingExt.MatchDiv(x);
        }
        internal static bool MatchIsinst_BigSpider(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<BigSpider>(x);
        }
        internal static bool MatchIsinst_Cicada(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<Cicada>(x);
        }
        internal static bool MatchIsinst_Fly(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<Fly>(x);
        }
        internal static bool MatchIsinst_InsectoidCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<InsectoidCreature>(x);
        }
        internal static bool MatchIsinst_IPlayerEdible(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<IPlayerEdible>(x);
        }
        internal static bool MatchIsinst_LizardAI_LizardTrackState(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<LizardAI.LizardTrackState>(x);
        }
        internal static bool MatchIsinst_KarmaFlower(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<KarmaFlower>(x);
        }
        internal static bool MatchIsinst_PuffBall(Instruction x)
        {
            return ILPatternMatchingExt.MatchIsinst<PuffBall>(x);
        }
        internal static bool MatchLdarg_0(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdarg(x, 0);
        }
        internal static bool MatchLdarg_1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdarg(x, 1);
        }
        internal static bool MatchLdarg_2(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdarg(x, 2);
        }
        internal static bool MatchLdcI4_M1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, -1);
        }
        internal static bool MatchLdcI4_0(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, 0);
        }
        internal static bool MatchLdcI4_1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, 1);
        }
        internal static bool MatchLdcI4_4(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, 4);
        }
        internal static bool MatchLdcI4_20(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, 20);
        }
        internal static bool MatchLdcI4_60(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcI4(x, 60);
        }
        internal static bool MatchLdcR4_0_1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 0.1f);
        }
        internal static bool MatchLdcR4_0_3(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 0.3f);
        }
        internal static bool MatchLdcR4_0_7(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 0.7f);
        }
        internal static bool MatchLdcR4_1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 1f);
        }
        internal static bool MatchLdcR4_2(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 2f);
        }
        internal static bool MatchLdcR4_2_3(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 2.3f);
        }
        internal static bool MatchLdcR4_7(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 7f);
        }
        internal static bool MatchLdcR4_60(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 60f);
        }
        internal static bool MatchLdcR4_1000(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdcR4(x, 1000f);
        }
        internal static bool MatchLdelema_AbstractRoomNode(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdelema<AbstractRoomNode>(x);
        }
        internal static bool MatchLdelemAny_WorldCoordinate(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdelemAny<WorldCoordinate>(x);
        }
        internal static bool MatchLdelemI4(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdelemI4(x);
        }
        internal static bool MatchLdelemRef(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdelemRef(x);
        }
        internal static bool MatchLdelemU1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdelemU1(x);
        }
        internal static bool MatchLdfld_AbstractCreature_creatureTemplate(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractCreature>(x, "creatureTemplate");
        }
        internal static bool MatchLdfld_AbstractCreatureAI_parent(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractCreatureAI>(x, "parent");
        }
        internal static bool MatchLdfld_AbstractCreature_state(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractCreature>(x, "state");
        }
        internal static bool MatchLdfld_AbstractCreatureAI_world(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractCreatureAI>(x, "world");
        }
        internal static bool MatchLdfld_AbstractPhysicalObject_type(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractPhysicalObject>(x, "type");
        }
        internal static bool MatchLdfld_AbstractRoom_connections(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractRoom>(x, "connections");
        }
        internal static bool MatchLdfld_AbstractRoom_creatures(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractRoom>(x, "creatures");
        }
        internal static bool MatchLdfld_AbstractRoom_nodes(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractRoom>(x, "nodes");
        }
        internal static bool MatchLdfld_AbstractRoomNode_type(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractRoomNode>(x, "type");
        }
        internal static bool MatchLdfld_AbstractWorldEntity_world(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<AbstractWorldEntity>(x, "world");
        }
        internal static bool MatchLdfld_BigEel_swimSpeed(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<BigEel>(x, "swimSpeed");
        }
        internal static bool MatchLdfld_BigEelGraphics_eel(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<BigEelGraphics>(x, "eel");
        }
        internal static bool MatchLdfld_BigSpider_jumpStamina(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<BigSpider>(x, "jumpStamina");
        }
        internal static bool MatchLdfld_BigSpider_spitter(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<BigSpider>(x, "spitter");
        }
        internal static bool MatchLdfld_BigSpiderAI_bug(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<BigSpiderAI>(x, "bug");
        }
        internal static bool MatchLdfld_Centipede_size(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Centipede>(x, "size");
        }
        internal static bool MatchLdfld_CentipedeAI_centipede(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<CentipedeAI>(x, "centipede");
        }
        internal static bool MatchLdfld_CentipedeGraphics_lightSource(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<CentipedeGraphics>(x, "lightSource");
        }
        internal static bool MatchLdfld_CollectiblesTracker_displayRegions(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<CollectiblesTracker>(x, "displayRegions");
        }
        internal static bool MatchLdfld_CollectiblesTracker_sprites(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<CollectiblesTracker>(x, "sprites");
        }
        internal static bool MatchLdfld_CreatureTemplate_type(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<CreatureTemplate>(x, "type");
        }
        internal static bool MatchLdfld_Creature_Grasp_grabbed(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Creature.Grasp>(x, "grabbed");
        }
        internal static bool MatchLdfld_GameSession_game(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<GameSession>(x, "game");
        }
        internal static bool MatchLdfld_IconSymbol_IconSymbolData_critType(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<IconSymbol.IconSymbolData>(x, "critType");
        }
        internal static bool MatchLdfld_Leech_school(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Leech>(x, "school");
        }
        internal static bool MatchLdfld_Leech_LeechSchool_prey(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Leech.LeechSchool>(x, "prey");
        }
        internal static bool MatchLdfld_Leech_LeechSchool_LeechPrey_creature(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Leech.LeechSchool.LeechPrey>(x, "creature");
        }
        internal static bool MatchLdfld_Lizard_animation(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Lizard>(x, "animation");
        }
        internal static bool MatchLdfld_LizardAI_LizardTrackState_vultureMask(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<LizardAI.LizardTrackState>(x, "vultureMask");
        }
        internal static bool MatchLdfld_LizardAI_LurkTracker_lizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<LizardAI.LurkTracker>(x, "lizard");
        }
        internal static bool MatchLdfld_LizardGraphics_lizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<LizardGraphics>(x, "lizard");
        }
        internal static bool MatchLdfld_PathFinder_world(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<PathFinder>(x, "world");
        }
        internal static bool MatchLdfld_Player_objectInStomach(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Player>(x, "objectInStomach");
        }
        internal static bool MatchLdfld_Player_swallowAndRegurgitateCounter(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Player>(x, "swallowAndRegurgitateCounter");
        }
        internal static bool MatchLdfld_Player_InputPackage_jmp(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Player.InputPackage>(x, "jmp");
        }
        internal static bool MatchLdfld_Player_InputPackage_thrw(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Player.InputPackage>(x, "thrw");
        }
        internal static bool MatchLdfld_RelationshipTracker_DynamicRelationship_state(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<RelationshipTracker.DynamicRelationship>(x, "state");
        }
        internal static bool MatchLdfld_RelationshipTracker_DynamicRelationship_trackerRep(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<RelationshipTracker.DynamicRelationship>(x, "trackerRep");
        }
        internal static bool MatchLdfld_RoomBorderExit_type(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<RoomBorderExit>(x, "type");
        }
        internal static bool MatchLdfld_ScavengersWorldAI_WorldFloodFiller_nodesMatrix(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<ScavengersWorldAI.WorldFloodFiller>(x, "nodesMatrix");
        }
        internal static bool MatchLdfld_ScavengersWorldAI_WorldFloodFiller_world(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<ScavengersWorldAI.WorldFloodFiller>(x, "world");
        }
        internal static bool MatchLdfld_ShortcutHandler_Vessel_creature(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<ShortcutHandler.Vessel>(x, "creature");
        }
        internal static bool MatchLdfld_Tracker_CreatureRepresentation_representedCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<Tracker.CreatureRepresentation>(x, "representedCreature");
        }
        internal static bool MatchLdfld_UpdatableAndDeletable_room(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<UpdatableAndDeletable>(x, "room");
        }
        internal static bool MatchLdfld_World_seaAccessNodes(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<World>(x, "seaAccessNodes");
        }
        internal static bool MatchLdfld_WorldCoordinate_abstractNode(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<WorldCoordinate>(x, "abstractNode");
        }
        internal static bool MatchLdfld_WorldCoordinate_room(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<WorldCoordinate>(x, "room");
        }
        internal static bool MatchLdfld_YellowAI_lizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdfld<YellowAI>(x, "lizard");
        }
        internal static bool MatchLdflda_Creature_inputWithDiagonals(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdflda<Creature>(x, "inputWithDiagonals");
        }
        internal static bool MatchLdflda_Creature_lastInputWithDiagonals(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdflda<Creature>(x, "lastInputWithDiagonals");
        }
        internal static bool MatchLdlen(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdlen(x);
        }
        internal static bool MatchLdloc_Any(Instruction x)
        {
            int num;
            return x.MatchLdloc(out num);
        }
        internal static bool MatchLdloc_InLoc1(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdloc(x, s_loc1);
        }
        internal static bool MatchLdloc_InLoc2(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdloc(x, s_loc2);
        }
        internal static bool MatchLdloc_OutLoc1(Instruction x)
        {
            return x.MatchLdloc(out InternalMatch.s_loc1);
        }
        internal static bool MatchLdloc_OutLoc2(Instruction x)
        {
            return x.MatchLdloc(out InternalMatch.s_loc2);
        }
        internal static bool MatchLdnull(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdnull(x);
        }
        internal static bool MatchLdsfld_AbstractPhysicalObject_AbstractObjectType_JellyFish(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<AbstractPhysicalObject.AbstractObjectType>(x, "JellyFish");
        }
        internal static bool MatchLdsfld_AbstractRoom_CreatureRoomAttraction_Forbidden(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<AbstractRoom.CreatureRoomAttraction>(x, "Forbidden");
        }
        internal static bool MatchLdsfld_AbstractRoomNode_Type_SeaExit(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<AbstractRoomNode.Type>(x, "SeaExit");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_BigEel(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "BigEel");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_BigSpider(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "BigSpider");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_BlackLizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "BlackLizard");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_CyanLizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "CyanLizard");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Leech(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Leech");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_MirosBird(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "MirosBird");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Overseer(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Overseer");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_PoleMimic(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "PoleMimic");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Salamander(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Salamander");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Slugcat(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Slugcat");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Snail(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Snail");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_SpitterSpider(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "SpitterSpider");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_Vulture(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "Vulture");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_WhiteLizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "WhiteLizard");
        }
        internal static bool MatchLdsfld_CreatureTemplate_Type_YellowLizard(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<CreatureTemplate.Type>(x, "YellowLizard");
        }
        internal static bool MatchLdsfld_Lizard_Animation_Spit(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<Lizard.Animation>(x, "Spit");
        }
        internal static bool MatchLdsfld_ModManager_MMF(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<ModManager>(x, "MMF");
        }
        internal static bool MatchLdsfld_ModManager_MSC(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<ModManager>(x, "MSC");
        }
        internal static bool MatchLdsfld_RainWorld_ShadPropLeviathanColorA(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<RainWorld>(x, "ShadPropLeviathanColorA");
        }
        internal static bool MatchLdsfld_RainWorld_ShadPropLeviathanColorB(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<RainWorld>(x, "ShadPropLeviathanColorB");
        }
        internal static bool MatchLdsfld_RainWorld_ShadPropLeviathanColorHead(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<RainWorld>(x, "ShadPropLeviathanColorHead");
        }
        internal static bool MatchLdsfld_SoundID_Egg_Bug_Scurry(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<SoundID>(x, "Egg_Bug_Scurry");
        }
        internal static bool MatchLdsfld_SoundID_Leviathan_Bite(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdsfld<SoundID>(x, "Leviathan_Bite");
        }
        internal static bool MatchLdstr__txt(Instruction x)
        {
            return ILPatternMatchingExt.MatchLdstr(x, ".txt");
        }
        internal static bool MatchMul(Instruction x)
        {
            return ILPatternMatchingExt.MatchMul(x);
        }
        internal static bool MatchNewarr_BodyChunk(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewarr<BodyChunk>(x);
        }
        internal static bool MatchNewarr_TailSegment(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewarr<TailSegment>(x);
        }
        internal static bool MatchNewarr_PhysicalObject_BodyChunkConnection(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewarr<PhysicalObject.BodyChunkConnection>(x);
        }
        internal static bool MatchNewobj_AbstractCreature(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<AbstractCreature>(x);
        }
        internal static bool MatchNewobj_BodyChunk(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<BodyChunk>(x);
        }
        internal static bool MatchNewobj_CentipedeShell(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<CentipedeShell>(x);
        }
        internal static bool MatchNewobj_Color(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<Color>(x);
        }
        internal static bool MatchNewobj_DaddyBubble(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<DaddyBubble>(x);
        }
        internal static bool MatchNewobj_DaddyRipple(Instruction x)
        {
            return ILPatternMatchingExt.MatchNewobj<DaddyRipple>(x);
        }
        internal static bool MatchRet(Instruction x)
        {
            return ILPatternMatchingExt.MatchRet(x);
        }
        internal static bool MatchStfld_BigEelGraphics_tailSwim(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<BigEelGraphics>(x, "tailSwim");
        }
        internal static bool MatchStfld_BodyChunk_vel(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<BodyChunk>(x, "vel");
        }
        internal static bool MatchStfld_CentipedeAI_annoyingCollisions(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<CentipedeAI>(x, "annoyingCollisions");
        }
        internal static bool MatchStfld_CentipedeAI_excitement(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<CentipedeAI>(x, "excitement");
        }
        internal static bool MatchStfld_CreatureState_meatLeft(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<CreatureState>(x, "meatLeft");
        }
        internal static bool MatchStfld_LizardAI_LizardTrackState_vultureMask(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<LizardAI.LizardTrackState>(x, "vultureMask");
        }
        internal static bool MatchStfld_NoiseTracker_hearingSkill(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<NoiseTracker>(x, "hearingSkill");
        }
        internal static bool MatchStfld_YellowAI_commFlicker(Instruction x)
        {
            return ILPatternMatchingExt.MatchStfld<YellowAI>(x, "commFlicker");
        }
        internal static bool MatchStloc_Any(Instruction x)
        {
            int num;
            return x.MatchStloc(out num);
        }
        internal static bool MatchStloc_InLoc1(Instruction x)
        {
            return ILPatternMatchingExt.MatchStloc(x, s_loc1);
        }
        internal static bool MatchStloc_OutLoc1(Instruction x)
        {
            return x.MatchStloc(out InternalMatch.s_loc1);
        }
        internal static bool MatchStloc_OutLoc2(Instruction x)
        {
            return x.MatchStloc(out InternalMatch.s_loc2);
        }
        internal static bool MatchSub(Instruction x)
        {
            return ILPatternMatchingExt.MatchSub(x);
        }
    }
}