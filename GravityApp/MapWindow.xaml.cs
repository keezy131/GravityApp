using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GravityApp.Models;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace GravityApp
{
    public partial class MapWindow : Window
    {
        private readonly string connectionString;
        private List<Area> areas;
        private List<Profile> profiles;
        private List<MapPoint> measurementPoints;

        public PlotModel MapModel { get; set; }

        public MapWindow()
        {
            InitializeComponent();

            try
            {
                connectionString = ConfigurationManager.ConnectionStrings["GravityDB"].ConnectionString;
                MapModel = new PlotModel { Title = "Схема участков и линий съёмки" };
                plotMap.Model = MapModel;

                areas = new List<Area>();
                profiles = new List<Profile>();
                measurementPoints = new List<MapPoint>();

                LoadProjects();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации карты: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProjects()
        {
            try
            {
                string query = "SELECT Id, Name FROM Projects ORDER BY Name";
                var projects = new List<Project> { new Project { Id = 0, Name = "Все проекты" } };

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            projects.Add(new Project { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                        }
                    }
                }

                cmbProject.ItemsSource = projects;
                if (cmbProject.Items.Count > 0)
                    cmbProject.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки проектов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAreas(int? projectId)
        {
            try
            {
                string query = @"SELECT Id, ProjectId, Name, Description, MinLatitude, MaxLatitude, MinLongitude, MaxLongitude 
                                FROM Areas WHERE 1=1";
                if (projectId.HasValue && projectId.Value > 0)
                    query += " AND ProjectId = @ProjectId";
                query += " ORDER BY Name";

                areas = new List<Area>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (projectId.HasValue && projectId.Value > 0)
                        cmd.Parameters.AddWithValue("@ProjectId", projectId.Value);

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            areas.Add(new Area
                            {
                                Id = reader.GetInt32(0),
                                ProjectId = reader.GetInt32(1),
                                Name = reader.GetString(2),
                                Description = reader.IsDBNull(3) ? null : reader.GetString(3),
                                MinLatitude = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                                MaxLatitude = reader.IsDBNull(5) ? 0 : reader.GetDouble(5),
                                MinLongitude = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                                MaxLongitude = reader.IsDBNull(7) ? 0 : reader.GetDouble(7)
                            });
                        }
                    }
                }

                var areasForCombo = new List<Area> { new Area { Id = 0, Name = "Все площади" } };
                areasForCombo.AddRange(areas);
                cmbArea.ItemsSource = areasForCombo;

                if (cmbArea.Items.Count > 0)
                    cmbArea.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки площадей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProfiles(int? areaId)
        {
            try
            {
                string query = @"SELECT Id, AreaId, Name, Length, StartLatitude, StartLongitude, EndLatitude, EndLongitude 
                                FROM Profiles WHERE 1=1";
                if (areaId.HasValue && areaId.Value > 0)
                    query += " AND AreaId = @AreaId";
                query += " ORDER BY Name";

                profiles = new List<Profile>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (areaId.HasValue && areaId.Value > 0)
                        cmd.Parameters.AddWithValue("@AreaId", areaId.Value);

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            profiles.Add(new Profile
                            {
                                Id = reader.GetInt32(0),
                                AreaId = reader.GetInt32(1),
                                Name = reader.GetString(2),
                                Length = reader.IsDBNull(3) ? 0 : reader.GetDouble(3),
                                StartLatitude = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                                StartLongitude = reader.IsDBNull(5) ? 0 : reader.GetDouble(5),
                                EndLatitude = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                                EndLongitude = reader.IsDBNull(7) ? 0 : reader.GetDouble(7)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профилей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMeasurementPoints(int? areaId = null)
        {
            try
            {
                string query = @"SELECT gm.Latitude, gm.Longitude, gm.Station, pr.Name AS ProfileName, gm.BouguerAnomaly 
                                FROM GravityMeasurements gm
                                INNER JOIN Profiles pr ON gm.ProfileId = pr.Id
                                INNER JOIN Areas a ON pr.AreaId = a.Id
                                WHERE gm.Latitude IS NOT NULL AND gm.Longitude IS NOT NULL";
                if (areaId.HasValue && areaId.Value > 0)
                    query += " AND a.Id = @AreaId";
                query += " ORDER BY pr.Name, gm.Station";

                measurementPoints = new List<MapPoint>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (areaId.HasValue && areaId.Value > 0)
                        cmd.Parameters.AddWithValue("@AreaId", areaId.Value);

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            measurementPoints.Add(new MapPoint
                            {
                                Latitude = reader.GetDouble(0),
                                Longitude = reader.GetDouble(1),
                                Station = reader.GetInt32(2),
                                ProfileName = reader.GetString(3),
                                BouguerAnomaly = reader.GetDouble(4)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки точек измерений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DrawMap()
        {
            try
            {
                if (MapModel == null)
                {
                    MapModel = new PlotModel { Title = "Схема участков и линий съёмки" };
                    plotMap.Model = MapModel;
                }

                MapModel.Series.Clear();
                MapModel.Annotations.Clear();
                MapModel.Axes.Clear();

                if (cmbDisplayMode.SelectedItem == null)
                {
                    txtStatus.Text = "Выберите режим отображения";
                    return;
                }

                string displayMode = (cmbDisplayMode.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Контуры участков";

                double minLat = 90, maxLat = -90, minLon = 180, maxLon = -180;
                bool hasData = false;

                if (areas != null && areas.Count > 0)
                {
                    foreach (var area in areas)
                    {
                        if (area.MinLatitude > 0 && area.MinLatitude < minLat) minLat = area.MinLatitude;
                        if (area.MaxLatitude > 0 && area.MaxLatitude > maxLat) maxLat = area.MaxLatitude;
                        if (area.MinLongitude > 0 && area.MinLongitude < minLon) minLon = area.MinLongitude;
                        if (area.MaxLongitude > 0 && area.MaxLongitude > maxLon) maxLon = area.MaxLongitude;
                        if (area.MinLatitude > 0 || area.MaxLatitude > 0) hasData = true;
                    }
                }

                if (measurementPoints != null && measurementPoints.Count > 0)
                {
                    foreach (var point in measurementPoints)
                    {
                        if (point.Latitude < minLat) minLat = point.Latitude;
                        if (point.Latitude > maxLat) maxLat = point.Latitude;
                        if (point.Longitude < minLon) minLon = point.Longitude;
                        if (point.Longitude > maxLon) maxLon = point.Longitude;
                        hasData = true;
                    }
                }

                if (profiles != null && profiles.Count > 0)
                {
                    foreach (var profile in profiles)
                    {
                        if (profile.StartLatitude > 0 && profile.StartLatitude < minLat) minLat = profile.StartLatitude;
                        if (profile.StartLatitude > 0 && profile.StartLatitude > maxLat) maxLat = profile.StartLatitude;
                        if (profile.StartLongitude > 0 && profile.StartLongitude < minLon) minLon = profile.StartLongitude;
                        if (profile.StartLongitude > 0 && profile.StartLongitude > maxLon) maxLon = profile.StartLongitude;
                        if (profile.EndLatitude > 0 && profile.EndLatitude < minLat) minLat = profile.EndLatitude;
                        if (profile.EndLatitude > 0 && profile.EndLatitude > maxLat) maxLat = profile.EndLatitude;
                        if (profile.EndLongitude > 0 && profile.EndLongitude < minLon) minLon = profile.EndLongitude;
                        if (profile.EndLongitude > 0 && profile.EndLongitude > maxLon) maxLon = profile.EndLongitude;
                        if (profile.StartLatitude > 0 || profile.EndLatitude > 0) hasData = true;
                    }
                }

                if (hasData && minLat != 90 && maxLat != -90 && minLon != 180 && maxLon != -180)
                {
                    double latMargin = (maxLat - minLat) * 0.1;
                    double lonMargin = (maxLon - minLon) * 0.1;
                    if (latMargin == 0) latMargin = 0.01;
                    if (lonMargin == 0) lonMargin = 0.01;

                    MapModel.Axes.Add(new LinearAxis
                    {
                        Position = AxisPosition.Bottom,
                        Title = "Долгота",
                        Minimum = minLon - lonMargin,
                        Maximum = maxLon + lonMargin
                    });
                    MapModel.Axes.Add(new LinearAxis
                    {
                        Position = AxisPosition.Left,
                        Title = "Широта",
                        Minimum = minLat - latMargin,
                        Maximum = maxLat + latMargin
                    });
                }

                switch (displayMode)
                {
                    case "Контуры участков":
                        DrawAreaContours();
                        break;
                    case "Линии съёмки":
                        DrawSurveyLines();
                        break;
                    case "Точки измерений":
                        DrawMeasurementPoints();
                        break;
                    case "Аномалии (цветом)":
                        DrawAnomalyPoints();
                        break;
                    default:
                        DrawAreaContours();
                        break;
                }

                MapModel.InvalidatePlot(true);
                txtStatus.Text = $"Отображено: {displayMode}. Объектов: {GetObjectsCount(displayMode)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отрисовке карты: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DrawAreaContours()
        {
            try
            {
                if (areas == null || areas.Count == 0)
                {
                    var textAnnotation = new TextAnnotation
                    {
                        Text = "Нет данных о контурах участков",
                        TextPosition = new DataPoint(0, 0),
                        FontSize = 14,
                        TextColor = OxyColors.Gray
                    };
                    MapModel.Annotations.Add(textAnnotation);
                    return;
                }

                foreach (var area in areas)
                {
                    if (area.MinLatitude > 0 && area.MaxLatitude > 0 && area.MinLongitude > 0 && area.MaxLongitude > 0)
                    {
                        var polygon = new PolygonAnnotation();
                        polygon.Points.Add(new DataPoint(area.MinLongitude, area.MinLatitude));
                        polygon.Points.Add(new DataPoint(area.MinLongitude, area.MaxLatitude));
                        polygon.Points.Add(new DataPoint(area.MaxLongitude, area.MaxLatitude));
                        polygon.Points.Add(new DataPoint(area.MaxLongitude, area.MinLatitude));
                        polygon.Points.Add(new DataPoint(area.MinLongitude, area.MinLatitude));
                        polygon.Fill = OxyColor.FromAColor(80, OxyColors.LightBlue);
                        polygon.Stroke = OxyColors.Blue;
                        polygon.StrokeThickness = 2;
                        MapModel.Annotations.Add(polygon);

                        var textPoint = new DataPoint((area.MinLongitude + area.MaxLongitude) / 2, (area.MinLatitude + area.MaxLatitude) / 2);
                        var textAnnotation = new TextAnnotation
                        {
                            Text = area.Name,
                            TextPosition = textPoint,
                            FontSize = 10,
                            FontWeight = OxyPlot.FontWeights.Bold,
                            Stroke = OxyColors.Black,
                            Background = OxyColors.White
                        };
                        MapModel.Annotations.Add(textAnnotation);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка отрисовки контуров: {ex.Message}", ex);
            }
        }

        private void DrawSurveyLines()
        {
            try
            {
                if (profiles == null || profiles.Count == 0)
                {
                    var textAnnotation = new TextAnnotation
                    {
                        Text = "Нет данных о линиях съёмки",
                        TextPosition = new DataPoint(0, 0),
                        FontSize = 14,
                        TextColor = OxyColors.Gray
                    };
                    MapModel.Annotations.Add(textAnnotation);
                    return;
                }

                var colors = new[] { OxyColors.Red, OxyColors.Green, OxyColors.Blue, OxyColors.Orange, OxyColors.Purple, OxyColors.Brown };
                int colorIndex = 0;

                foreach (var profile in profiles)
                {
                    if (profile.StartLatitude != 0 && profile.StartLongitude != 0 &&
                        profile.EndLatitude != 0 && profile.EndLongitude != 0)
                    {
                        var lineSeries = new LineSeries
                        {
                            Title = profile.Name,
                            Color = colors[colorIndex % colors.Length],
                            StrokeThickness = 2,
                            MarkerType = MarkerType.Circle,
                            MarkerSize = 4
                        };
                        lineSeries.Points.Add(new DataPoint(profile.StartLongitude, profile.StartLatitude));
                        lineSeries.Points.Add(new DataPoint(profile.EndLongitude, profile.EndLatitude));
                        MapModel.Series.Add(lineSeries);
                        colorIndex++;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка отрисовки линий съёмки: {ex.Message}", ex);
            }
        }

        private void DrawMeasurementPoints()
        {
            try
            {
                if (measurementPoints == null || measurementPoints.Count == 0)
                {
                    var textAnnotation = new TextAnnotation
                    {
                        Text = "Нет данных о точках измерений",
                        TextPosition = new DataPoint(0, 0),
                        FontSize = 14,
                        TextColor = OxyColors.Gray
                    };
                    MapModel.Annotations.Add(textAnnotation);
                    return;
                }

                var scatterSeries = new ScatterSeries
                {
                    Title = "Точки измерений",
                    MarkerType = MarkerType.Circle,
                    MarkerSize = 5,
                    MarkerFill = OxyColors.Red
                };

                foreach (var point in measurementPoints)
                {
                    scatterSeries.Points.Add(new ScatterPoint(point.Longitude, point.Latitude, 5, point.Station));
                }
                MapModel.Series.Add(scatterSeries);
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка отрисовки точек: {ex.Message}", ex);
            }
        }

        private void DrawAnomalyPoints()
        {
            try
            {
                if (measurementPoints == null || measurementPoints.Count == 0)
                {
                    var textAnnotation = new TextAnnotation
                    {
                        Text = "Нет данных об аномалиях",
                        TextPosition = new DataPoint(0, 0),
                        FontSize = 14,
                        TextColor = OxyColors.Gray
                    };
                    MapModel.Annotations.Add(textAnnotation);
                    return;
                }

                double minAnomaly = measurementPoints.Min(p => p.BouguerAnomaly);
                double maxAnomaly = measurementPoints.Max(p => p.BouguerAnomaly);
                double range = maxAnomaly - minAnomaly;
                if (range == 0) range = 1;

                var colors = new[] { OxyColors.Blue, OxyColors.Cyan, OxyColors.Green, OxyColors.Yellow, OxyColors.Orange, OxyColors.Red };

                foreach (var point in measurementPoints)
                {
                    double normalized = (point.BouguerAnomaly - minAnomaly) / range;
                    int colorIdx = (int)(normalized * (colors.Length - 1));
                    if (colorIdx >= colors.Length) colorIdx = colors.Length - 1;
                    if (colorIdx < 0) colorIdx = 0;
                    OxyColor color = colors[colorIdx];

                    var marker = new ScatterSeries
                    {
                        Title = $"{point.ProfileName} - ПК{point.Station}: {point.BouguerAnomaly:F2} мГал",
                        MarkerType = MarkerType.Circle,
                        MarkerSize = 8,
                        MarkerFill = color,
                        MarkerStroke = OxyColors.Black,
                        MarkerStrokeThickness = 0.5
                    };
                    marker.Points.Add(new ScatterPoint(point.Longitude, point.Latitude));
                    MapModel.Series.Add(marker);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка отрисовки аномалий: {ex.Message}", ex);
            }
        }

        private int GetObjectsCount(string displayMode)
        {
            switch (displayMode)
            {
                case "Контуры участков": return areas?.Count ?? 0;
                case "Линии съёмки": return profiles?.Count ?? 0;
                case "Точки измерений": return measurementPoints?.Count ?? 0;
                case "Аномалии (цветом)": return measurementPoints?.Count ?? 0;
                default: return 0;
            }
        }

        private void CmbProject_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbProject.SelectedItem is Project selectedProject)
                {
                    int? projectId = selectedProject.Id == 0 ? (int?)null : selectedProject.Id;
                    LoadAreas(projectId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbArea_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbArea.SelectedItem is Area selectedArea)
                {
                    int? areaId = selectedArea.Id == 0 ? (int?)null : selectedArea.Id;
                    LoadProfiles(areaId);
                    LoadMeasurementPoints(areaId);
                    DrawMap();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbDisplayMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                DrawMap();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadProjects();
                if (cmbProject.Items.Count > 0)
                    cmbProject.SelectedIndex = 0;
                DrawMap();
                txtStatus.Text = "Данные обновлены";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "PNG файлы (*.png)|*.png",
                    DefaultExt = ".png",
                    FileName = $"map_export_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (dialog.ShowDialog() == true)
                {
                    if (plotMap.ActualWidth > 0 && plotMap.ActualHeight > 0)
                    {
                        var encoder = new PngBitmapEncoder();
                        var bitmap = new RenderTargetBitmap((int)plotMap.ActualWidth, (int)plotMap.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(plotMap);
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));

                        using (var stream = File.Create(dialog.FileName))
                        {
                            encoder.Save(stream);
                        }
                        txtStatus.Text = $"Экспортировано в: {dialog.FileName}";
                    }
                    else
                    {
                        MessageBox.Show("Не удалось экспортировать: окно графика ещё не отрисовано", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}