using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using Prism.Mvvm;
using View = Autodesk.Revit.DB.View;

namespace RevitOSA.ExeViewTranformUtils.Models
{
    public class RVTViewModel : BindableBase
    {
        public View RVTView;
        public ViewPlan RVTViewPlan;
        public XYZ Loc;
        public int Scale;
        public string TitleName;

        private Document _doc;

        private string _name;
        public string Name { get => _name; set { _name = value; } }

        private string _levelName;
        public string LevelName { get => _levelName; }

        private double _botClipPlane;
        public double BotClipPlane { get => _botClipPlane; }

        private double _topClipPlane;
        public double TopClipPlane { get => _topClipPlane; }

        private double _cutPlane;
        public double CutPlane { get => _cutPlane; }

        private double _viewDepPlane;
        public double ViewDeplane { get => _viewDepPlane; }


        public RVTViewModel(ViewPlan rvtView) 
        {
            _doc = rvtView.Document;
            RVTViewPlan = rvtView;
            _name = rvtView.Name;
            _levelName = rvtView.GenLevel.Name;

            PlanViewRange viewRange = rvtView.GetViewRange();
            _botClipPlane = Math.Round(viewRange.GetOffset(PlanViewPlane.BottomClipPlane) * 304.8);
            _topClipPlane = Math.Round(viewRange.GetOffset(PlanViewPlane.TopClipPlane) * 304.8);
            _cutPlane = Math.Round(viewRange.GetOffset(PlanViewPlane.CutPlane) * 304.8);
            _viewDepPlane = Math.Round(viewRange.GetOffset(PlanViewPlane.ViewDepthPlane) * 304.8);
        }

        public RVTViewModel(Viewport rvtViewport)
        {
            _doc = rvtViewport.Document;
            RVTView = _doc.GetElement(rvtViewport.ViewId) as View;
            Name = RVTView.Name;
            TitleName = RVTView.get_Parameter(BuiltInParameter.VIEW_DESCRIPTION).AsString();
            Loc = rvtViewport.GetBoxCenter();
            Scale = RVTView.Scale;
        }

        public List<ElementId> GetOwnedByViewElementIds() => [.. new FilteredElementCollector(_doc).WherePasses(new VisibleInViewFilter(_doc, RVTView.Id)).ToElementIds()];
    }
}
