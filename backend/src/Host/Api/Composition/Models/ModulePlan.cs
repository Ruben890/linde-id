using Commons.Contracts.Modules;

namespace LindeId.Api.Composition.Models;

public sealed record ModulePlan(IReadOnlyList<IModule> Modules);
