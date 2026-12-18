using StardewValley;
using System.Collections.Generic;
using System.Linq;
using SObject = StardewValley.Object;

namespace HappyHomeDesigner.Menus
{
	internal class BigObjectEntry : VariantEntry<SObject>
	{
		/// <inheritdoc/>
		public BigObjectEntry(SObject Item) : base(Item){}

		/// <inheritdoc/>
		public BigObjectEntry(SObject Item, Season season, string seasonName, ICollection<string> favorites) : 
			base(Item, season, seasonName, favorites, "Craftable_"){}

		/// <inheritdoc/>
		public override SObject GetOne()
			=> Item.getOne() as SObject;

		/// <inheritdoc/>
		public override IReadOnlyList<VariantEntry<SObject>> GetVariants()
		{
			if (!HasVariants)
				return [new BigObjectEntry(Item)];

			var variants = ModEntry.api.GetVariants(Item).Select(f => new BigObjectEntry((SObject)f));
			return [new BigObjectEntry(Item), .. variants];
		}
	}
}
