namespace PrintCostCalculator3d.Models.Documentation
{
    public static class CommunityManager
    {
#if OpenSource
        public static string GithubUrl => "https://github.com/AndreasReitberger/3dPrintCostCalculatorPro";
        public static string GithubSourceCodeUrl => "https://github.com/AndreasReitberger/3dPrintCostCalculatorPro";
#else
        public static string GithubUrl => "https://github.com/AndreasReitberger/3D-Print-Cost-Calculator";
        public static string GithubSourceCodeUrl => "https://github.com/AndreasReitberger/3D-Print-Cost-Calculator";
#endif
        public static string GitterUrl => "";
    }
}
