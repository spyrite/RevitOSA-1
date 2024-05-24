using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualBasic;

namespace RevitOSA.ExeViewTranformUtils
{
    [Transaction(TransactionMode.Manual)]
    public class CopyFromDocToDoc : IExternalCommand
    {
        private string _targetPath;
        private Document _sourceDoc;
        private Document _targetDoc;
        private List<double> _targetDocLevelElevations;
        private Dictionary<Grid, GridCache.View2DData> _targetGridsDict;
        private CopyPasteOptions _copyPasteOptions;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            _targetPath = Interaction.InputBox("¬ведите путь к файлу:");


            _sourceDoc = inputData.Doc;
            _targetDoc = inputData.UIApp.Application.OpenDocumentFile(_targetPath);
            _targetDocLevelElevations = (from level in new FilteredElementCollector(_targetDoc).OfClass(typeof(Level)).Cast<Level>()
                                       select Math.Round(level.Elevation*304.8)).ToList();
            _copyPasteOptions = new CopyPasteOptions();

            List<ElementId> idsToCopy = inputData.SelectedElemIds.ToList();
            Dictionary<ElementId, ViewCache> viewIdsToCopyDict = new Dictionary<ElementId, ViewCache>();

            foreach (ElementId id in idsToCopy)
            {
                Element elem = inputData.Doc.GetElement(id);
                if (elem is View) viewIdsToCopyDict.Add(elem.Id, null);
            }

            List<ElementId> viewIdsToCopy = viewIdsToCopyDict.Keys.ToList();
            foreach (ElementId id in viewIdsToCopy)
            {
                View view = inputData.Doc.GetElement(id) as View;
                
                ViewCache viewCache = new ViewCache(view);
                viewCache.GetAnnotationIds();
                viewIdsToCopyDict[view.Id] = viewCache;

                if (view.GenLevel != null
                    && !_targetDocLevelElevations.Contains(Math.Round(view.GenLevel.Elevation * 304.8)))
                    idsToCopy.Add(view.GenLevel.Id);
            }

            foreach (ElementId id in viewIdsToCopyDict.Keys) idsToCopy.Remove(id);

            using (Transaction tx = new Transaction(_targetDoc, "Test"))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start();

                if (idsToCopy.Count > 0) ElementTransformUtils.CopyElements(_sourceDoc, idsToCopy, _targetDoc, null, new CopyPasteOptions()).ToList();

                if (viewIdsToCopyDict.Count > 0)
                {
                    List<ElementId> newViewIds = ElementTransformUtils.CopyElements(_sourceDoc, viewIdsToCopyDict.Keys, _targetDoc, null, _copyPasteOptions).ToList();
                    for (int i = 0; i < viewIdsToCopyDict.Count; i++)
                    {
                        View sourceView = _sourceDoc.GetElement(viewIdsToCopyDict.Keys.ToList()[i]) as View;
                        View targetView = _targetDoc.GetElement(newViewIds[i]) as View;

                        FillTargetGridDict(sourceView, targetView);
                        MatchGridPresentation(sourceView, targetView);

                        ElementTransformUtils.CopyElements(sourceView, viewIdsToCopyDict[sourceView.Id].AnnotationIds, targetView, null, _copyPasteOptions);
                    }
                }
                tx.Commit();
            }

            return Result.Succeeded;
        }

        private void FillTargetGridDict(View sourceView, View targetView)
        {
            _targetGridsDict = new Dictionary<Grid, GridCache.View2DData>();
            foreach (Grid grid in new FilteredElementCollector(_targetDoc, targetView.Id).OfClass(typeof(Grid)).Cast<Grid>())
                _targetGridsDict.Add(grid, new GridCache.View2DData());

            List<string> targetGridNames = (from grid in _targetGridsDict.Keys
                                            select grid.Name).ToList();

            List<Grid> sourceGrids = new FilteredElementCollector(_sourceDoc, sourceView.Id).OfClass(typeof(Grid)).Cast<Grid>().ToList();
            List<GridCache.View2DData> sourceGridDatas = (from grid in sourceGrids
                                                          select GridCache.GetGridView2DData(grid, sourceView)).ToList();
            
            List<ElementId> gridIdsToCopy = new List<ElementId>();
            foreach (Grid sourceGrid in sourceGrids) if (!targetGridNames.Contains(sourceGrid.Name)) gridIdsToCopy.Add(sourceGrid.Id);
            
            if (gridIdsToCopy.Count > 0)
            {
                List<ElementId> newGridIds = ElementTransformUtils.CopyElements(sourceView, gridIdsToCopy, targetView, null, _copyPasteOptions).ToList();
                foreach (ElementId id in newGridIds) _targetGridsDict.Add(_targetDoc.GetElement(id) as Grid, new GridCache.View2DData());
            }

            List<Grid> targetGrids = _targetGridsDict.Keys.ToList();
            foreach (Grid targetGrid in targetGrids)
            {
                foreach (GridCache.View2DData data in sourceGridDatas)
                {
                    if (data.Name == targetGrid.Name)
                    {
                        _targetGridsDict[targetGrid] = data;
                        break;
                    }
                }
            }
        }

        private void MatchGridPresentation(View sourceView, View targetView)
        {
            foreach (Grid targetGrid in _targetGridsDict.Keys)
            {
                GridCache.View2DData sourceGridData = _targetGridsDict[targetGrid];
                if (sourceGridData.Name != null) targetGrid.SetCurveInView(DatumExtentType.ViewSpecific, targetView, sourceGridData.Curves.First());
            }

            _targetDoc.Regenerate();

            foreach (Grid targetGrid in _targetGridsDict.Keys)
            {
                GridCache.View2DData sourceGridData = _targetGridsDict[targetGrid];  
                if (sourceGridData.Name != null)
                {
                    if (sourceGridData.VisibleBubbles.First()) targetGrid.ShowBubbleInView(DatumEnds.End0, targetView);
                    else targetGrid.HideBubbleInView(DatumEnds.End0, targetView);

                    if (sourceGridData.VisibleBubbles.Last()) targetGrid.ShowBubbleInView(DatumEnds.End1, targetView);
                    else targetGrid.HideBubbleInView(DatumEnds.End1, targetView);

                    try
                    {
                        if (sourceGridData.Leaders.First() != null)
                        {
                            targetGrid.AddLeader(DatumEnds.End0, targetView);
                            targetGrid.SetLeader(DatumEnds.End0, targetView, sourceGridData.Leaders.First());
                        }
                        if (sourceGridData.Leaders.Last() != null)
                        {
                            targetGrid.AddLeader(DatumEnds.End1, targetView);
                            targetGrid.SetLeader(DatumEnds.End1, targetView, sourceGridData.Leaders.Last());
                        }
                    }
                    catch (Exception ex) { continue; }
                }
            }

            _targetDoc.Regenerate();

        }
    }
}
