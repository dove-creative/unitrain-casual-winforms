using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // Diagram view: time runs left to right over 800 pixels and each station has a row.
    // A train line is a chain of nodes; a node is confirmed only on a station row.
    public partial class Stage2Scene
    {
        // Internal
        // Station rows in panel coordinates and the rail node of each station.
        private static readonly (int Row, int Node)[] _stationRows =
        {
            (75, 11),
            (95, 13),
            (200, 8),
            (220, 6),
            (305, 0),
            (325, 1),
        };
        private static readonly (string Image, Point Position, Size Size)[] _stationLabels =
        {
            ("Station100.bmp", new Point(60, 315), new Size(74, 148)),
            ("Station101.bmp", new Point(60, 210), new Size(74, 148)),
            ("Station102.bmp", new Point(60, 85), new Size(74, 148)),
        };
        private static readonly Vector2 _stationLabelScale = new(0.6f, 0.6f);
        // Rows in diagram-box coordinates that the cursor snaps to, besides the top and bottom rows.
        private static readonly int[] _snapRows = { 70, 175, 195, 280 };
        private static readonly (string Image, Color LineColor)[] _trainLines =
        {
            ("RedTrainButton.bmp", Color.FromArgb(255, 170, 0)),
            ("GreenTrainButton.bmp", Color.FromArgb(109, 214, 0)),
        };
        private static readonly Color _rowColor = Color.FromArgb(66, 66, 0);
        private static readonly Color _timeCursorColor = Color.FromArgb(255, 130, 0);

        private readonly Layer _diagramView = new();
        private readonly List<LineObject>[] _nodes = { new(), new() };
        private readonly List<LineObject>[] _segments = { new(), new() };
        private DiagramMode _diagramMode;
        private DrawStep _drawStep;
        private EditStep _editStep;
        private Point _diagramPoint;
        private int _selectedTrain;
        private Color _lineColor;
        private LineObject? _editingNode;
        private LineObject? _lastNode;
        private LineObject? _editingSegment;

        private GameObject DiagramBoard => _diagramView[0][0];
        private GameObject ChapterButton => _diagramView[0][1];
        private GameObject StartButton => _diagramView[0][2];
        private GameObject EditButton => _diagramView[2][_trainLines.Length];
        private GameObject DiagramBox => _diagramView[3][0];
        private GameObject TimeCursor => _diagramView[4][0];


        // Content --------------------
        // Construction
        private void InitializeDiagram()
        {
            var panel = DiagramPanel;
            _diagramView.Add(new Group
            {
                new GameObject(ResourceFolder + "DiagramBoard.bmp", new Point(464, 225), new Size(928, 450),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
                new GameObject(ResourceFolder + "ChapterButton.bmp", new Point(840, 415), new Size(80, 30),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
                new GameObject(ResourceFolder + "Diagram/StartButton.bmp", new Point(60, 415), new Size(26, 26),
                    panel.Image, Vector2.One, RenderMode.Transparent, panel),
            });

            _diagramView.Add(new Group());
            foreach (var label in _stationLabels)
            {
                _diagramView[1].Add(new GameObject(ResourceFolder + "Diagram/" + label.Image, label.Position,
                    label.Size, panel.Image, _stationLabelScale, RenderMode.Transparent, panel));
            }

            _diagramView.Add(new Group());
            for (var i = 0; i < _trainLines.Length; i++)
            {
                _diagramView[2].Add(new GameObject(ResourceFolder + "Diagram/" + _trainLines[i].Image,
                    new Point(130 + 50 * i, 415), new Size(26, 26), panel.Image, Vector2.One, RenderMode.Transparent,
                    panel));
            }

            _diagramView[2].Add(new GameObject(ResourceFolder + "Diagram/EditButton.bmp", new Point(750, 415),
                new Size(30, 30), panel.Image, Vector2.One, RenderMode.Transparent, panel));

            _diagramView.Add(new Group
            {
                new GameObject(ResourceFolder + "Diagram/DiagramBox.bmp", new Point(500, 200), new Size(800, 350),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
            });
            foreach (var (row, _) in _stationRows)
                _diagramView[3].Add(new GameObject(new[] { new Point(90, row), new Point(910, row) }, panel.Image, 2,
                    _rowColor, panel));

            _diagramView.Add(new Group
            {
                new GameObject(new[] { new Point(100, 25), new Point(100, 375) }, panel.Image, 5, _timeCursorColor,
                    panel)
                {
                    IsVisible = false,
                },
            });
        }

        // Frames
        private void UpdateDiagram()
        {
            switch (_diagramMode)
            {
                case DiagramMode.Standby:
                    UpdateDiagramButtons();
                    break;
                case DiagramMode.Draw:
                    UpdateDrawing();
                    break;
                case DiagramMode.Edit:
                    UpdateEditing();
                    break;
            }

            UpdateStartButton();
            DrawLayer(_diagramView);
            DrawLines();
        }

        private void DrawLines()
        {
            for (var train = 0; train < _segments.Length; train++)
            {
                foreach (var segment in _segments[train])
                    segment.Draw();
                foreach (var node in _nodes[train])
                    node.Draw();
            }
        }

        // Buttons
        private void UpdateDiagramButtons()
        {
            for (var i = 0; i < _trainLines.Length; i++)
            {
                if (!UpdateButton(_diagramView[2][i])) continue;

                _lineColor = _trainLines[i].LineColor;
                _selectedTrain = i;
                _diagramMode = DiagramMode.Draw;
                return;
            }

            if (UpdateButton(EditButton)) _diagramMode = DiagramMode.Edit;
        }

        private void UpdateStartButton()
        {
            if (!UpdateButton(StartButton)) return;

            EditButton.Frame = 0;
            StartButton.Frame = 2;
            _isRunStarting = true;
            _gameMode = GameMode.Validating;
        }

        private void UpdateViewButton()
        {
            if (_gameMode != GameMode.Editing) return;

            if (UpdateButton(ChapterButton)) _view = View.DiagramToChapter;
        }

        // Drawing
        // The node under the cursor follows it; a left click on a station row confirms it and starts the next
        // segment, and a right click removes the unconfirmed node and ends the line.
        private void UpdateDrawing()
        {
            UpdateDiagramPoint();
            switch (_drawStep)
            {
                case DrawStep.Ready:
                    _editingNode = AddNode();
                    _editingSegment = AddSegment(_editingNode, _editingNode);
                    _editingSegment.Connections.Add(_editingNode);
                    _drawStep = DrawStep.Drawing;
                    break;
                case DrawStep.Drawing:
                    if (_resources.RightButton == KeyState.Hit) FinishLine();

                    if (_resources.LeftButton == KeyState.Hit
                        && TryGetStation(_editingNode!.Position.Y, out var station))
                        ConfirmNode(station);
                    _editingNode!.MoveTo(_diagramPoint);
                    _editingSegment!.UpdatePoints();
                    break;
            }
        }

        private void ConfirmNode(LineObject station)
        {
            var segments = _segments[_selectedTrain];
            if (_editingSegment!.Connections.Count < 2) RemoveLast(segments);

            _editingNode!.Station = station;
            _lastNode = _editingNode;
            _editingNode = AddNode();
            _editingSegment = AddSegment(_lastNode, _editingNode);
            _editingSegment.Connections.Add(_lastNode);
            _editingSegment.Connections.Add(_editingNode);
            _lastNode.Connections.Add(_editingSegment);
            _editingNode.Connections.Add(_editingSegment);
        }

        private void FinishLine()
        {
            var nodes = _nodes[_selectedTrain];
            var segments = _segments[_selectedTrain];
            if (_lastNode == null && _editingSegment!.Connections.Count < 2)
            {
                RemoveLast(nodes);
                RemoveLast(segments);
            }
            else
            {
                RemoveLast(nodes);
                RemoveLast(nodes[nodes.Count - 1].Connections);
                RemoveLast(segments);
                _lastNode = null;
                if (nodes[nodes.Count - 1].Connections.Count < 1) RemoveLast(nodes);
            }

            SortSegments();
            _drawStep = DrawStep.Ready;
            _diagramMode = DiagramMode.Standby;
        }

        private LineObject AddNode()
        {
            var node = new LineObject(ResourceFolder + "Diagram/Node.bmp", _diagramPoint, new Size(10, 10),
                DiagramPanel.Image, Vector2.One, RenderMode.Transparent, DiagramPanel);
            _nodes[_selectedTrain].Add(node);
            return node;
        }

        private LineObject AddSegment(LineObject from, LineObject to)
        {
            var points = new[]
            {
                new Point((int)from.Position.X, (int)from.Position.Y),
                new Point((int)to.Position.X, (int)to.Position.Y),
            };
            var segment = new LineObject(points, DiagramPanel.Image, 10, _lineColor, DiagramPanel);
            _segments[_selectedTrain].Add(segment);
            return segment;
        }

        // Editing
        // A dragged node follows the cursor until it is released on a station row; a right click ends editing.
        private void UpdateEditing()
        {
            UpdateDiagramPoint();
            switch (_editStep)
            {
                case EditStep.Ready:
                    if (_resources.LeftButton == KeyState.Hit)
                    {
                        _editingNode = _nodes.Take(_trains.Count).SelectMany(nodes => nodes)
                            .FirstOrDefault(node => node.Collider.Contains(_resources.MousePosition));
                        if (_editingNode != null) _editStep = EditStep.Dragging;
                    }
                    else if (_resources.RightButton == KeyState.Hit)
                    {
                        EditButton.Frame = 0;
                        SortSegments();
                        _diagramMode = DiagramMode.Standby;
                    }

                    break;
                case EditStep.Dragging:
                    if (_resources.LeftButton != KeyState.Press
                        && TryGetStation(_editingNode!.Position.Y, out var station))
                    {
                        _editingNode.Station = station;
                        _editStep = EditStep.Ready;
                        return;
                    }

                    _editingNode!.MoveTo(_diagramPoint);
                    foreach (var segment in _editingNode.Connections)
                        segment.UpdatePoints();
                    break;
            }
        }

        // Orders each segment from left to right and the segments by start time.
        private void SortSegments()
        {
            var segments = _segments[_selectedTrain];
            foreach (var segment in segments)
            {
                if (segment.Connections[1].Position.X < segment.Connections[0].Position.X)
                    segment.Connections.Reverse();
            }

            var sorted = segments.OrderBy(segment => segment.Connections[0].Position.X).ToList();
            segments.Clear();
            segments.AddRange(sorted);
        }

        // Cursor
        // Converts the cursor into a panel point inside the diagram box, snapped to the edges and station rows.
        private void UpdateDiagramPoint()
        {
            var box = DiagramBox.Collider;
            var x = Math.Min(Math.Max(_resources.MousePosition.X - box.Left, 0), 800);
            var y = Math.Min(Math.Max(_resources.MousePosition.Y - box.Top, 50), 300);
            if (x < 20) x = 0;
            else if (800 - x < 20) x = 800;

            if (y - 50 < 20) y = 50;
            else if (_snapRows.Any(row => Math.Abs(row - y) < 10)) y = _snapRows.First(row => Math.Abs(row - y) < 10);
            else if (300 - y < 20) y = 300;

            var board = DiagramBoard.Collider;
            _diagramPoint = new Point(x + box.Left - board.Left, y + box.Top - board.Top);
        }

        private bool TryGetStation(float row, out LineObject station)
        {
            foreach (var (stationRow, node) in _stationRows)
            {
                if (row != stationRow) continue;

                station = _railNodes[node];
                return true;
            }

            station = null!;
            return false;
        }

        // Types
        private enum DiagramMode
        {
            Standby,
            Draw,
            Edit,
        }

        private enum DrawStep
        {
            Ready,
            Drawing,
        }

        private enum EditStep
        {
            Ready,
            Dragging,
        }
    }
}
