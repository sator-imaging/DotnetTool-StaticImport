// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores")]
[assembly: SuppressMessage("SatorImaging_StructAnalyzer", "SMA0032:Implicit Boxing Conversion")]
[assembly: SuppressMessage(
    "SatorImaging_MidFlowBranchAnalyzer",
    "SMA8032:Non-Local Exit from Loop"
)]
[assembly: SuppressMessage("SatorImaging_CatchAnalyzer", "SMA8011:Catch-All Block without Throw")]
[assembly: SuppressMessage("SatorImaging_LambdaAnalyzer", "SMA7002:Lambda Allocation")]
[assembly: SuppressMessage("SatorImaging_StructAnalyzer", "SMA0030:Invalid Struct Constructor")]
