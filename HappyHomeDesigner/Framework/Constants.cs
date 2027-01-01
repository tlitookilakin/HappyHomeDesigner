global using static HappyHomeDesigner.Framework.IdConstants;
using HappyHomeDesigner.Data;

namespace HappyHomeDesigner.Framework;

internal static class IdConstants
{
	public const string CATALOGUE_ID = MOD_ID + "_Catalogue";
	public const string COLLECTORS_ID = MOD_ID + "_CollectorsCatalogue";
	public const string DELUXE_ID = MOD_ID + "_DeluxeCatalogue";
	public const string CARD_ID = MOD_ID + "_MembershipCard";
	public const string CARD_MAIL = MOD_ID + "_CardMail";
	public const string CARD_FLAG = MOD_ID + "_IsCollectorMember";
	public const string PORTABLE_ID = MOD_ID + "_HandCatalogue";
	public const string FAIRY_MAIL = MOD_ID + "_FairyMail";
	public const string BLUEPRINT_ID = MOD_ID + "_BlueprintBook";
	public const string DYNAMIC_PATH = "Mods/" + MOD_ID + "/DynamicTexture";
	public const string COLLECTOR_MAIL = MOD_ID + "_CollectorMail";
	public const string DELUXE_MAIL = MOD_ID + "_DeluxeMail";

	public static Configuration Config => Configuration.Cfg;
}
