using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.ValueGeneration;
using SeqGuid = SequentialGuid.SequentialGuid;
using SeqSqlGuid = SequentialGuid.SequentialSqlGuid;

namespace SequentialGuid.EntityFrameworkCore;

/// <summary>
/// Model-finalizing convention that assigns RFC 9562 v7 sequential value generators to every
/// <see cref="Guid"/>, <see cref="SeqGuid"/>, and <see cref="SeqSqlGuid"/> primary-key property
/// that has no explicitly configured generator.
/// </summary>
sealed class SequentialGuidValueGenerationConvention(bool sqlServerByteOrder) : IModelFinalizingConvention
{
	// Factories are stateless; share one instance per generator type across the model.
	static readonly Func<IProperty, ITypeBase, ValueGenerator> _guid =
		static (_, _) => new SequentialGuidValueGenerator();
	static readonly Func<IProperty, ITypeBase, ValueGenerator> _sqlGuid =
		static (_, _) => new SequentialSqlGuidValueGenerator();
	static readonly Func<IProperty, ITypeBase, ValueGenerator> _struct =
		static (_, _) => new SequentialGuidStructValueGenerator();
	static readonly Func<IProperty, ITypeBase, ValueGenerator> _sqlStruct =
		static (_, _) => new SequentialSqlGuidStructValueGenerator();

	/// <inheritdoc/>
	public void ProcessModelFinalizing(
		IConventionModelBuilder modelBuilder,
		IConventionContext<IConventionModelBuilder> context)
	{
		foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
		{
			var key = entityType.FindPrimaryKey();
			if (key is null)
				continue;
			foreach (var property in key.Properties)
			{
				// The default sentinel is the zero value for all three types: EF Core 10+ derives it
				// without running the structs' parameterless constructors (which produce live GUIDs).
				var factory =
					property.ClrType == typeof(Guid) ? (sqlServerByteOrder ? _sqlGuid : _guid) :
					property.ClrType == typeof(SeqGuid) ? _struct :
					property.ClrType == typeof(SeqSqlGuid) ? _sqlStruct :
					null;
				if (factory is null)
					continue;
				// EF's configuration-source precedence ensures that any DataAnnotation- or
				// Explicit-source factory already on the property cannot be overridden by
				// these Convention-source calls.
				property.Builder.HasValueGenerator(factory);
				property.Builder.ValueGenerated(ValueGenerated.OnAdd);
			}
		}
	}
}
