using System;
using NXOpen;

public class NXJournal
{
    public static void Main(string[] args)
    {
        NXOpen.Session theSession = NXOpen.Session.GetSession();
        NXOpen.Part workPart = theSession.Parts.Work;
        NXOpen.Part displayPart = theSession.Parts.Display;
        NXOpen.ListingWindow listingWindow = theSession.ListingWindow;

        NXOpen.Assemblies.Explosion explosion = workPart.ComponentAssembly.Explosions.Create("Explosion 2");
        explosion.Show(workPart.ModelingViews.WorkView);
        listingWindow.WriteLine("Created explosion");

        NXOpen.Positioning.ComponentPositioner componentPositioner = explosion.GetPositioner();
        componentPositioner.ClearNetwork();
        componentPositioner.BeginAssemblyConstraints();
        listingWindow.WriteLine("Created component positioner");
        bool allowInterpartPositioning = theSession.Preferences.Assemblies.InterpartPositioning;

        NXOpen.Positioning.Network network = componentPositioner.EstablishNetwork();
        NXOpen.Positioning.ComponentNetwork componentNetwork = ((NXOpen.Positioning.ComponentNetwork) network);
        componentNetwork.MoveObjectsState = true;
        componentNetwork.DisplayComponent = workPart.ComponentAssembly.RootComponent;
        listingWindow.WriteLine("Created component positioner");

        NXOpen.Assemblies.ExplodedComponent[] selectedcomponents = new NXOpen.Assemblies.ExplodedComponent[1];
        NXOpen.Assemblies.ExplodedComponent explodedComponent = ((NXOpen.Assemblies.ExplodedComponent)explosion.RootComponent.FindObject("COMPONENT aaa00754 1"));
        selectedcomponents[0] = explodedComponent;
        int numberofcomponentsexplodes = explosion.AutoExplodeSelectedComponents(false, selectedcomponents);
        listingWindow.WriteLine("Selected component for explosion");

        componentNetwork.Solve();
        listingWindow.WriteLine("Solved explosion");

        componentPositioner.ClearNetwork();
        componentPositioner.EndAssemblyConstraints();
        theSession.CleanUpFacetedFacesAndEdges();
        listingWindow.WriteLine("Completed");
    }
    public static int GetUnloadOption(string dummy)
    {
        return (int)NXOpen.Session.LibraryUnloadOption.Immediately;
    }
}
