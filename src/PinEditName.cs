namespace ValheimNavigation
{
    internal static class PinEditName
    {
        // null means no live input; an empty live input is an intentional
        // deletion of the previous name, not a reason to reuse the draft.
        internal static string Latest(string draft,string live)=>live??draft??"";
        internal static string Clean(string value)=>(value??"").Replace("<","").Replace(">","").Trim();
    }
}
