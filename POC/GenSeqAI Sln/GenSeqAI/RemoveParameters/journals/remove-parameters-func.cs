public static Feature RemoveParametric(Body[] body)
    {
        Feature fet = null;
        try
        {
            NXOpen.Features.RemoveParametersBuilder removeParametersBuilder1 = workPart.Features.CreateRemoveParametersBuilder();
            bool added1 = removeParametersBuilder1.Objects.Add(body);
            theUfSession.Ui.SetStatus("Please wait utility is still running...");
            NXOpen.NXObject nXObject1 = removeParametersBuilder1.Commit();
            fet = nXObject1 as Feature;
            removeParametersBuilder1.Destroy();
        }
        catch (Exception ex)
        {
        }
        return fet;
    }