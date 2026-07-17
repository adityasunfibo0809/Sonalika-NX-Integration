using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NXOpen.Assemblies;
using static NXOpen.CAE.PostCustomHeaderLines;

namespace ExplodedComponents
{
    internal class Program
    {
        public static void Main(string[] args)
        {
            NXOpen.Session theSession = NXOpen.Session.GetSession();
            NXOpen.Part workPart = theSession.Parts.Work;
            NXOpen.Part displayPart = theSession.Parts.Display;
            NXOpen.ListingWindow listingWindow = theSession.ListingWindow;

            listingWindow.Open();
            listingWindow.WriteLine("Explosion components");

            NXOpen.Assemblies.Explosion explosion = displayPart.ComponentAssembly.Explosions.Create($"Explosion");
            NXOpen.Assemblies.Component[] explodedComponents = explosion.RootComponent.GetChildren();

            foreach(NXOpen.Assemblies.Component component in explodedComponents)
            {
                NXOpen.Assemblies.ExplodedComponent explodedComponent = (NXOpen.Assemblies.ExplodedComponent) component;
                listingWindow.WriteLine($"Name: {explodedComponent.DisplayName} Tag: {explodedComponent.Tag}");
            }

            NXOpen.Assemblies.Component rootComponent = displayPart.ComponentAssembly.RootComponent;
            List<NXOpen.Assemblies.Component> componentList = new List<NXOpen.Assemblies.Component>();
            listingWindow.WriteLine("Assembly components");

            foreach (NXOpen.Assemblies.Component component in rootComponent.GetChildren())
            {
                listingWindow.WriteLine($"Name: {component.DisplayName} Tag: {component.Tag}");
            }
        }

        public static int GetUnloadOption(string dummy)
        {
            return (int)NXOpen.Session.LibraryUnloadOption.Immediately;
        }
    }
}
