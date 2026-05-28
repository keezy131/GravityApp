using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using GravityApp.Models;

namespace GravityApp
{
    public partial class EditWindow : Window
    {
        public GravityMeasurement Measurement { get; private set; }
        private readonly string connectionString;

        public EditWindow()
        {
            try
            {
                InitializeComponent();
                connectionString = ConfigurationManager.ConnectionStrings["GravityDB"].ConnectionString;
                Measurement = new GravityMeasurement { MeasureDate = DateTime.Now };
                dpMeasureDate.SelectedDate = Measurement.MeasureDate;
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public EditWindow(GravityMeasurement measurement) : this()
        {
            try
            {
                Measurement = measurement;
                LoadSelectedValues();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных для редактирования: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadComboBoxes()
        {
            LoadProjects();
        }

        private void LoadProjects()
        {
            try
            {
                string query = "SELECT Id, Name FROM Projects ORDER BY Name";
                var projects = new List<Project>();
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
                cmbProject.DisplayMemberPath = "Name";
                cmbProject.SelectedValuePath = "Id";
                if (projects.Count > 0 && Measurement.ProjectId == 0)
                    cmbProject.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки проектов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAreas(int projectId)
        {
            try
            {
                string query = "SELECT Id, Name FROM Areas WHERE ProjectId = @ProjectId ORDER BY Name";
                var areas = new List<Area>();
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProjectId", projectId);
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
                cmbArea.DisplayMemberPath = "Name";
                cmbArea.SelectedValuePath = "Id";
                if (areas.Count > 0)
                    cmbArea.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки площадей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProfiles(int areaId)
        {
            try
            {
                string query = "SELECT Id, Name FROM Profiles WHERE AreaId = @AreaId ORDER BY Name";
                var profiles = new List<Profile>();
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@AreaId", areaId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            profiles.Add(new Profile { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                        }
                    }
                }
                cmbProfile.ItemsSource = profiles;
                cmbProfile.DisplayMemberPath = "Name";
                cmbProfile.SelectedValuePath = "Id";
                if (profiles.Count > 0)
                    cmbProfile.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профилей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSelectedValues()
        {
            try
            {
                if (Measurement.ProjectId > 0)
                    cmbProject.SelectedValue = Measurement.ProjectId;
                if (Measurement.AreaId > 0)
                    cmbArea.SelectedValue = Measurement.AreaId;
                if (Measurement.ProfileId > 0)
                    cmbProfile.SelectedValue = Measurement.ProfileId;
                txtStation.Text = Measurement.Station.ToString();
                txtObserved.Text = Measurement.ObservedGravity.ToString();
                dpMeasureDate.SelectedDate = Measurement.MeasureDate;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки выбранных значений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbProject_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbProject.SelectedValue != null && cmbProject.SelectedValue is int projectId && projectId > 0)
                {
                    LoadAreas(projectId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbArea_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cmbArea.SelectedValue != null && cmbArea.SelectedValue is int areaId && areaId > 0)
                {
                    LoadProfiles(areaId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (cmbProject.SelectedValue == null)
                {
                    MessageBox.Show("Выберите проект.");
                    return;
                }
                if (cmbArea.SelectedValue == null)
                {
                    MessageBox.Show("Выберите площадь.");
                    return;
                }
                if (cmbProfile.SelectedValue == null)
                {
                    MessageBox.Show("Выберите профиль.");
                    return;
                }
                if (string.IsNullOrEmpty(txtStation.Text))
                {
                    MessageBox.Show("Введите номер пикета.");
                    return;
                }
                if (string.IsNullOrEmpty(txtObserved.Text))
                {
                    MessageBox.Show("Введите измеренное значение силы тяжести.");
                    return;
                }

                Measurement.ProjectId = (int)cmbProject.SelectedValue;
                Measurement.AreaId = (int)cmbArea.SelectedValue;
                Measurement.ProfileId = (int)cmbProfile.SelectedValue;
                Measurement.Station = int.Parse(txtStation.Text);
                Measurement.ObservedGravity = double.Parse(txtObserved.Text);
                Measurement.MeasureDate = dpMeasureDate.SelectedDate ?? DateTime.Now;

                if (chkAutoCalculate.IsChecked == true)
                {
                    CalculateDerivedValues();
                }

                DialogResult = true;
                Close();
            }
            catch (FormatException ex)
            {
                MessageBox.Show($"Ошибка в числовых полях: {ex.Message}", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateDerivedValues()
        {
            try
            {
                int station = Measurement.Station;
                double observedGravity = Measurement.ObservedGravity;

                double baseLatitude = 55.0;
                double baseLongitude = 82.0;
                double baseElevation = 150.0;

                double latitude = baseLatitude + (station * 0.0001);
                double longitude = baseLongitude + (station * 0.0001);
                double elevation = baseElevation + (station * 0.2);

                double normalGravity = 978000.0 * (1 + 0.0053024 * Math.Pow(Math.Sin(latitude * Math.PI / 180), 2)
                                          - 0.0000058 * Math.Pow(Math.Sin(2 * latitude * Math.PI / 180), 2));

                double freeAirCorrection = 0.3086 * elevation;
                double bouguerCorrection = 0.0419 * 2.67 * elevation;
                double bouguerAnomaly = observedGravity - (normalGravity - freeAirCorrection + bouguerCorrection);

                Measurement.Latitude = Math.Round(latitude, 6);
                Measurement.Longitude = Math.Round(longitude, 6);
                Measurement.Elevation = Math.Round(elevation, 1);
                Measurement.BouguerAnomaly = Math.Round(bouguerAnomaly, 2);

                txtAutoInfo.Text = $"Авто: Ш={Measurement.Latitude}°, Д={Measurement.Longitude}°, В={Measurement.Elevation}м, Аномалия={Measurement.BouguerAnomaly} мГал";
            }
            catch (Exception ex)
            {
                txtAutoInfo.Text = $"Ошибка расчёта: {ex.Message}";
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}