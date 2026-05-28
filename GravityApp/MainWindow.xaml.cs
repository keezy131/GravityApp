using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using GravityApp.Models;
using OxyPlot;
using OxyPlot.Series;

namespace GravityApp
{
    public partial class MainWindow : Window
    {
        private readonly string connectionString;
        private DataTable dataTable;
        private int? currentProjectId = null;
        private int? currentAreaId = null;
        private int? currentProfileId = null;
        private int? currentStation = null;

        public PlotModel PlotModel { get; set; }

        public MainWindow(string currentUser = null)
        {
            try
            {
                InitializeComponent();
                connectionString = ConfigurationManager.ConnectionStrings["GravityDB"].ConnectionString;
                PlotModel = new PlotModel { Title = "Аномалия Буге по профилям" };
                DataContext = this;
                if (!string.IsNullOrEmpty(currentUser))
                    this.Title += $" - Пользователь: {currentUser}";
                LoadProjects();
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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
                string query;
                var areas = new List<Area> { new Area { Id = 0, Name = "Все площади" } };
                if (projectId.HasValue && projectId.Value > 0)
                    query = "SELECT Id, Name FROM Areas WHERE ProjectId = @ProjectId ORDER BY Name";
                else
                    query = "SELECT Id, Name FROM Areas ORDER BY Name";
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
                            areas.Add(new Area { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                        }
                    }
                }
                cmbArea.ItemsSource = areas;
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
                var profiles = new List<Profile> { new Profile { Id = 0, Name = "Все профили" } };
                if (areaId.HasValue && areaId.Value > 0)
                {
                    string query = "SELECT Id, Name FROM Profiles WHERE AreaId = @AreaId ORDER BY Name";
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@AreaId", areaId.Value);
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                profiles.Add(new Profile { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                            }
                        }
                    }
                }
                cmbProfile.ItemsSource = profiles;
                cmbProfile.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профилей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadStations(int? profileId)
        {
            try
            {
                var stations = new List<int> { 0 };
                if (profileId.HasValue && profileId.Value > 0)
                {
                    string query = @"SELECT DISTINCT Station FROM GravityMeasurements WHERE ProfileId = @ProfileId ORDER BY Station";
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ProfileId", profileId.Value);
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                stations.Add(reader.GetInt32(0));
                            }
                        }
                    }
                }
                cmbStation.ItemsSource = stations;
                cmbStation.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пикетов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadData()
        {
            try
            {
                string query = @"SELECT gm.Id, gm.ProjectId, gm.AreaId, gm.ProfileId,
                                p.Name AS ProjectName, a.Name AS AreaName, 
                                pr.Name AS ProfileName, gm.Station, gm.Latitude, 
                                gm.Longitude, gm.Elevation, gm.ObservedGravity, 
                                gm.BouguerAnomaly, gm.MeasureDate
                         FROM GravityMeasurements gm
                         LEFT JOIN Projects p ON gm.ProjectId = p.Id
                         LEFT JOIN Areas a ON gm.AreaId = a.Id
                         LEFT JOIN Profiles pr ON gm.ProfileId = pr.Id
                         WHERE 1=1";

                if (currentProjectId.HasValue && currentProjectId.Value > 0)
                    query += " AND gm.ProjectId = @ProjectId";
                if (currentAreaId.HasValue && currentAreaId.Value > 0)
                    query += " AND gm.AreaId = @AreaId";
                if (currentProfileId.HasValue && currentProfileId.Value > 0)
                    query += " AND gm.ProfileId = @ProfileId";
                if (currentStation.HasValue && currentStation.Value > 0)
                    query += " AND gm.Station = @Station";

                query += " ORDER BY p.Name, a.Name, pr.Name, gm.Station";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (currentProjectId.HasValue && currentProjectId.Value > 0)
                        cmd.Parameters.AddWithValue("@ProjectId", currentProjectId.Value);
                    if (currentAreaId.HasValue && currentAreaId.Value > 0)
                        cmd.Parameters.AddWithValue("@AreaId", currentAreaId.Value);
                    if (currentProfileId.HasValue && currentProfileId.Value > 0)
                        cmd.Parameters.AddWithValue("@ProfileId", currentProfileId.Value);
                    if (currentStation.HasValue && currentStation.Value > 0)
                        cmd.Parameters.AddWithValue("@Station", currentStation.Value);

                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    dataTable = new DataTable();
                    adapter.Fill(dataTable);
                    dgMeasurements.ItemsSource = dataTable.DefaultView;
                }

                UpdatePlot();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbProject_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbProject.SelectedItem is Project selectedProject)
                {
                    currentProjectId = selectedProject.Id == 0 ? (int?)null : selectedProject.Id;
                    LoadAreas(currentProjectId);
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выборе проекта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbArea_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbArea.SelectedItem is Area selectedArea)
                {
                    currentAreaId = selectedArea.Id == 0 ? (int?)null : selectedArea.Id;
                    LoadProfiles(currentAreaId);
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выборе площади: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbProfile_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbProfile.SelectedItem is Profile selectedProfile)
                {
                    currentProfileId = selectedProfile.Id == 0 ? (int?)null : selectedProfile.Id;
                    LoadStations(currentProfileId);
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выборе профиля: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbStation_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbStation.SelectedItem is int selectedStation)
                {
                    currentStation = selectedStation == 0 ? (int?)null : selectedStation;
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выборе пикета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var editWindow = new EditWindow();
                if (editWindow.ShowDialog() == true)
                {
                    InsertRecord(editWindow.Measurement);
                    LoadData();
                    LoadProjects();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InsertRecord(GravityMeasurement m)
        {
            try
            {
                string query = @"INSERT INTO GravityMeasurements 
                            (ProjectId, AreaId, ProfileId, Station, Latitude, Longitude, 
                             Elevation, ObservedGravity, BouguerAnomaly, MeasureDate)
                         VALUES 
                            (@ProjectId, @AreaId, @ProfileId, @Station, @Lat, @Lon, 
                             @Elev, @Obs, @Boug, @Date)";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProjectId", m.ProjectId);
                    cmd.Parameters.AddWithValue("@AreaId", m.AreaId);
                    cmd.Parameters.AddWithValue("@ProfileId", m.ProfileId);
                    cmd.Parameters.AddWithValue("@Station", m.Station);
                    cmd.Parameters.AddWithValue("@Lat", m.Latitude);
                    cmd.Parameters.AddWithValue("@Lon", m.Longitude);
                    cmd.Parameters.AddWithValue("@Elev", m.Elevation);
                    cmd.Parameters.AddWithValue("@Obs", m.ObservedGravity);
                    cmd.Parameters.AddWithValue("@Boug", m.BouguerAnomaly);
                    cmd.Parameters.AddWithValue("@Date", m.MeasureDate);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при вставке записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataRowView selectedRow = dgMeasurements.SelectedItem as DataRowView;
                if (selectedRow == null)
                {
                    MessageBox.Show("Выберите запись для редактирования.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var measurement = new GravityMeasurement
                {
                    Id = Convert.ToInt32(selectedRow["Id"]),
                    ProjectId = Convert.ToInt32(selectedRow["ProjectId"]),
                    AreaId = Convert.ToInt32(selectedRow["AreaId"]),
                    ProfileId = Convert.ToInt32(selectedRow["ProfileId"]),
                    Station = Convert.ToInt32(selectedRow["Station"]),
                    Latitude = Convert.ToDouble(selectedRow["Latitude"]),
                    Longitude = Convert.ToDouble(selectedRow["Longitude"]),
                    Elevation = Convert.ToDouble(selectedRow["Elevation"]),
                    ObservedGravity = Convert.ToDouble(selectedRow["ObservedGravity"]),
                    BouguerAnomaly = Convert.ToDouble(selectedRow["BouguerAnomaly"]),
                    MeasureDate = Convert.ToDateTime(selectedRow["MeasureDate"])
                };

                var editWindow = new EditWindow(measurement);
                if (editWindow.ShowDialog() == true)
                {
                    UpdateRecord(editWindow.Measurement);
                    LoadData();
                    LoadProjects();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при редактировании: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateRecord(GravityMeasurement m)
        {
            try
            {
                string query = @"UPDATE GravityMeasurements SET 
                            ProjectId = @ProjectId, 
                            AreaId = @AreaId, 
                            ProfileId = @ProfileId, 
                            Station = @Station, 
                            Latitude = @Lat, 
                            Longitude = @Lon, 
                            Elevation = @Elev, 
                            ObservedGravity = @Obs, 
                            BouguerAnomaly = @Boug, 
                            MeasureDate = @Date 
                         WHERE Id = @Id";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", m.Id);
                    cmd.Parameters.AddWithValue("@ProjectId", m.ProjectId);
                    cmd.Parameters.AddWithValue("@AreaId", m.AreaId);
                    cmd.Parameters.AddWithValue("@ProfileId", m.ProfileId);
                    cmd.Parameters.AddWithValue("@Station", m.Station);
                    cmd.Parameters.AddWithValue("@Lat", m.Latitude);
                    cmd.Parameters.AddWithValue("@Lon", m.Longitude);
                    cmd.Parameters.AddWithValue("@Elev", m.Elevation);
                    cmd.Parameters.AddWithValue("@Obs", m.ObservedGravity);
                    cmd.Parameters.AddWithValue("@Boug", m.BouguerAnomaly);
                    cmd.Parameters.AddWithValue("@Date", m.MeasureDate);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataRowView selectedRow = dgMeasurements.SelectedItem as DataRowView;
                if (selectedRow == null)
                {
                    MessageBox.Show("Выберите запись для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                int id = Convert.ToInt32(selectedRow["Id"]);
                if (MessageBox.Show($"Удалить запись с ID {id}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    string query = "DELETE FROM GravityMeasurements WHERE Id = @Id";
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                    LoadData();
                    LoadProjects();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                currentProjectId = null;
                currentAreaId = null;
                currentProfileId = null;
                currentStation = null;
                cmbProject.SelectedIndex = 0;
                LoadProjects();
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSelectItems_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectWindow = new SelectItemsWindow();
                selectWindow.Owner = this;
                selectWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии справочников: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnMap_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var mapWindow = new MapWindow();
                mapWindow.Owner = this;
                mapWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии схемы участков: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPlot_Click(object sender, RoutedEventArgs e)
        {
            UpdatePlot();
        }

        private void UpdatePlot()
        {
            try
            {
                if (dataTable == null || dataTable.Rows.Count == 0)
                {
                    PlotModel.Series.Clear();
                    PlotModel.InvalidatePlot(true);
                    return;
                }
                var profiles = dataTable.AsEnumerable()
                    .GroupBy(r => new { Project = r.Field<string>("ProjectName"), Area = r.Field<string>("AreaName"), Profile = r.Field<string>("ProfileName") })
                    .Where(g => !string.IsNullOrEmpty(g.Key.Profile))
                    .OrderBy(g => g.Key.Project).ThenBy(g => g.Key.Area).ThenBy(g => g.Key.Profile);
                PlotModel.Series.Clear();
                foreach (var group in profiles)
                {
                    var series = new LineSeries
                    {
                        Title = $"{group.Key.Project} - {group.Key.Area} - {group.Key.Profile}",
                        MarkerType = MarkerType.Circle,
                        MarkerSize = 4,
                        MarkerStroke = OxyColors.Black,
                        StrokeThickness = 2
                    };
                    var sortedRows = group.OrderBy(r => r.Field<int>("Station"));
                    foreach (var row in sortedRows)
                    {
                        double station = row.Field<int>("Station");
                        double anomaly = row.Field<double>("BouguerAnomaly");
                        series.Points.Add(new DataPoint(station, anomaly));
                    }
                    PlotModel.Series.Add(series);
                }
                PlotModel.Axes.Clear();
                PlotModel.Axes.Add(new OxyPlot.Axes.LinearAxis
                {
                    Position = OxyPlot.Axes.AxisPosition.Bottom,
                    Title = "Пикет",
                    MajorGridlineStyle = LineStyle.Solid,
                    MinorGridlineStyle = LineStyle.Dot
                });
                PlotModel.Axes.Add(new OxyPlot.Axes.LinearAxis
                {
                    Position = OxyPlot.Axes.AxisPosition.Left,
                    Title = "Аномалия Буге (мГал)",
                    MajorGridlineStyle = LineStyle.Solid,
                    MinorGridlineStyle = LineStyle.Dot
                });
                PlotModel.InvalidatePlot(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при построении графика: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}