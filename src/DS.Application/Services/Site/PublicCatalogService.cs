using System.Globalization;
using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class PublicCatalogService(IDataDbContext dataDb)
    {
        public async Task<List<PublicCatalogActivityDto>> GetActivities()
        {
            var activities = await dataDb.Activities
                .AsNoTracking()
                .Where(activity => activity.IsCatalogPublished
                    && activity.ReviewStatus == ActivityReviewStatus.Approved
                    && activity.Catalog != null)
                .Select(activity => new PublicCatalogActivityDto
                {
                    Id = activity.Id,
                    Name = activity.Catalog.Name,
                    Summary = activity.Catalog.Summary,
                    Description = activity.Catalog.Description,
                    ImagePublicId = activity.Catalog.ImageFile != null
                        && activity.Catalog.ImageFile.IsPublic
                        && activity.Catalog.ImageFile.Status == StoredFileStatus.Ready
                            ? activity.Catalog.ImageFile.PublicId
                            : null,
                    Categories = activity.Catalog.Categories
                        .OrderBy(category => category.Name)
                        .Select(category => category.Name)
                        .ToList()
                })
                .ToListAsync();

            var ids = activities.Select(activity => activity.Id).ToList();
            var timeslots = await dataDb.ActivityTimeslots
                .AsNoTracking()
                .Where(timeslot => ids.Contains(timeslot.ActivityId))
                .OrderBy(timeslot => timeslot.StartTime)
                .ToListAsync();

            foreach (var activity in activities)
            {
                activity.TimeslotStarts = timeslots
                    .Where(timeslot => timeslot.ActivityId == activity.Id)
                    .Select(timeslot => timeslot.StartTime)
                    .ToList();
            }

            return activities.OrderBy(activity => activity.Name, StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), true)).ToList();
        }
    }
}
