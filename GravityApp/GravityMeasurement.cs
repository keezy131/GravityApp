using System;
using System.Collections.Generic;

namespace GravityApp.Models
{
    public class GravityMeasurement
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; }
        public int AreaId { get; set; }
        public string AreaName { get; set; }
        public int ProfileId { get; set; }
        public string ProfileName { get; set; }
        public int Station { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Elevation { get; set; }
        public double ObservedGravity { get; set; }
        public double BouguerAnomaly { get; set; }
        public DateTime MeasureDate { get; set; }
    }

    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public class Area
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public double MinLatitude { get; set; }
        public double MaxLatitude { get; set; }
        public double MinLongitude { get; set; }
        public double MaxLongitude { get; set; }
    }

    public class Profile
    {
        public int Id { get; set; }
        public int AreaId { get; set; }
        public string Name { get; set; }
        public double Length { get; set; }
        public double StartLatitude { get; set; }
        public double StartLongitude { get; set; }
        public double EndLatitude { get; set; }
        public double EndLongitude { get; set; }
    }

    public class MapPoint
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int Station { get; set; }
        public string ProfileName { get; set; }
        public double BouguerAnomaly { get; set; }
    }
}