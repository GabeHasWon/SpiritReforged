using SpiritReforged.Common;
using SpiritReforged.Common.ItemCommon;
using SpiritReforged.Common.ItemCommon.Abstract;
using SpiritReforged.Common.MathHelpers;
using SpiritReforged.Common.Visuals;
using SpiritReforged.Content.Particles;
using System.IO;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;

namespace SpiritReforged.Content.Underground.Items;

public class MortarTube : ModItem
{
	public class GrenadeProjectileLoader : ModSystem
	{
		private static readonly HashSet<int> GrenadeProjectiles = [];

		public static bool IsGrenadeProjectile(int type) => GrenadeProjectiles.Contains(type);

		public override void PostSetupContent()
		{
			List<int> grenadeItems = [];
			for (int type = 0; type < SpiritSets.Grenade.Length; type++)
			{
				if (SpiritSets.Grenade[type])
				{
					grenadeItems.Add(type);
					GrenadeProjectiles.Add(ContentSamples.ItemsByType[type].shoot);
				}
			}

			ItemEvents.CreateItemDefaults(item =>
			{
				item.ammo = ItemID.Grenade;
				item.notAmmo = true;
			}, grenadeItems.ToArray());
		}
	}

	public class MortarGlobalProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		private bool _firedFromMortar;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => GrenadeProjectileLoader.IsGrenadeProjectile(entity.type);

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_ItemUse_WithAmmo ammoSource && ammoSource.Item.type == ModContent.ItemType<MortarTube>())
				_firedFromMortar = true;
		}

		public override void AI(Projectile projectile) => base.AI(projectile);

		public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (_firedFromMortar)
				projectile.PrepareBombToBlow();
		}

		public override bool OnTileCollide(Projectile projectile, Vector2 oldVelocity)
		{
			if (_firedFromMortar)
			{
				projectile.PrepareBombToBlow();
				projectile.timeLeft = Math.Min(projectile.timeLeft, 2);
			}

			return true;
		}

		public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter) => bitWriter.WriteBit(_firedFromMortar);
		public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader) => _firedFromMortar = bitReader.ReadBit();
	}

	public override void SetDefaults()
	{
		Item.DefaultToBow(50, 4, true);
		Item.UseSound = SoundID.Item61;
		Item.useAmmo = ItemID.Grenade;
		Item.damage = 35;
	}

	public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
	{
		float speed = velocity.Length();
		velocity = ArcVelocityHelper.GetArcVel(position, Main.MouseWorld, 0.16f, speed, true);
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
	{
		for (int i = 0; i < 10; i++)
		{
			Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8, 8), DustID.Torch, velocity * 0.1f).noGravity = true;
		}

		for (int i = 0; i < 3; i++)
			ParticleRenderers.OverPlayers.Add(new CompositeSmoke(position + Main.rand.NextVector2Circular(8, 8), Vector2.Normalize(velocity), Color.Lerp(Color.Black, Color.Gray, Main.rand.NextFloat()) * 0.5f, 60));

		return true;
	}

	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
	{
		Player player = drawInfo.drawPlayer;
		Vector2 origin = new(10, 18);

		drawInfo.DrawDataCache.Add(ReloadableItem.GetDrawHeld(drawData with { rotation = 0 }, drawInfo.drawPlayer, origin, out float armRotation, null));
		player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);

		return false;
	}
}