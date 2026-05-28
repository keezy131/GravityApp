using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using GravityApp.Models;

namespace GravityApp
{
    public partial class SelectItemsWindow : Window
    {
        private readonly string connectionString;

        public SelectItemsWindow()
        {
            InitializeComponent();
            connectionString = ConfigurationManager.ConnectionStrings["GravityDB"].ConnectionString;
            LoadAllData();
        }

        private void LoadAllData()
        {
            LoadProjects();
        }

        private void LoadProjects()
        {
            try
            {
                string query = "SELECT Id, Name, Description FROM Projects ORDER BY Name";
                var projects = new List<Project>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            projects.Add(new Project
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Description = reader.IsDBNull(2) ? null : reader.GetString(2)
                            });
                        }
                    }
                }
                lbProjects.ItemsSource = projects;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки проектов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAreas(int projectId)
        {
            try
            {
                string query = "SELECT Id, ProjectId, Name, Description FROM Areas WHERE ProjectId = @ProjectId ORDER BY Name";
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
                            areas.Add(new Area
                            {
                                Id = reader.GetInt32(0),
                                ProjectId = reader.GetInt32(1),
                                Name = reader.GetString(2),
                                Description = reader.IsDBNull(3) ? null : reader.GetString(3)
                            });
                        }
                    }
                }
                lbAreas.ItemsSource = areas;
                lbProfiles.ItemsSource = null;
                lbStations.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки площадей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProfiles(int areaId)
        {
            try
            {
                string query = "SELECT Id, AreaId, Name, Length FROM Profiles WHERE AreaId = @AreaId ORDER BY Name";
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
                            profiles.Add(new Profile
                            {
                                Id = reader.GetInt32(0),
                                AreaId = reader.GetInt32(1),
                                Name = reader.GetString(2),
                                Length = reader.IsDBNull(3) ? 0 : reader.GetDouble(3)
                            });
                        }
                    }
                }
                lbProfiles.ItemsSource = profiles;
                lbStations.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профилей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadStations(int profileId)
        {
            try
            {
                // Получаем уникальные номера пикетов для выбранного профиля
                string query = @"SELECT DISTINCT Station FROM GravityMeasurements 
                                WHERE ProfileId = @ProfileId ORDER BY Station";
                var stations = new List<int>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProfileId", profileId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            stations.Add(reader.GetInt32(0));
                        }
                    }
                }
                lbStations.ItemsSource = stations;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пикетов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LbProjects_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (lbProjects.SelectedItem is Project selectedProject)
            {
                LoadAreas(selectedProject.Id);
            }
        }

        private void LbAreas_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (lbAreas.SelectedItem is Area selectedArea)
            {
                LoadProfiles(selectedArea.Id);
            }
        }

        private void LbProfiles_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (lbProfiles.SelectedItem is Profile selectedProfile)
            {
                LoadStations(selectedProfile.Id);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAllData();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}