using System;


namespace HideUnHide
{
    internal class Program
    {
        public static void Main(string[] args)
        {
            NXOpen.Session theSession = NXOpen.Session.GetSession();
            NXOpen.Part workPart = theSession.Parts.Work;
            NXOpen.Part displayPart = theSession.Parts.Display;

            NXOpen.Assemblies.Component rootComponent = displayPart.ComponentAssembly.RootComponent;
            rootComponent.Blank();
        }
    }
}
