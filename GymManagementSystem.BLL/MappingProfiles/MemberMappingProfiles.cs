using AutoMapper;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;

namespace GymManagementSystem.BLL.MappingProfiles;

public class MemberMappingProfiles : Profile
{
    public MemberMappingProfiles()
    {
        CreateMap<Member, MemberDetailsViewModel>()
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address == null ? "No Address Attached" : $"{src.Address.BuildingNumber} - {src.Address.Street} - {src.Address.City}"))
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
            .ForMember(dest => dest.DateOfBirth, opt => opt.MapFrom(src => src.DateOfBirth.ToString("d/M/yyyy")));

        CreateMap<Member, MemberViewModel>()
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
            .ForMember(dest => dest.HasLogin, opt => opt.MapFrom(src => src.ApplicationUserId != null));


        CreateMap<Member, MemberToUpdateViewModel>()
            .ForMember(dest => dest.BuildingNumber, opt => opt.MapFrom(src => src.Address == null ? 0 : src.Address.BuildingNumber))
            .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.Address == null ? "" : src.Address.City))
            .ForMember(dest => dest.Street, opt => opt.MapFrom(src => src.Address == null ? "" : src.Address.Street))
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
            .ForMember(dest => dest.Height, opt => opt.MapFrom(src => src.HealthRecord == null ? 0 : src.HealthRecord.Height))
            .ForMember(dest => dest.Weight, opt => opt.MapFrom(src => src.HealthRecord == null ? 0 : src.HealthRecord.Weight))
            .ForMember(dest => dest.BloodType, opt => opt.MapFrom(src => src.HealthRecord == null ? null : src.HealthRecord.BloodType))
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src => src.HealthRecord == null ? null : src.HealthRecord.Note));

        CreateMap<MemberToUpdateViewModel, Member>()
            .ForMember(dest => dest.Photo, opt => opt.Ignore())
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => ParseGender(src.Gender)))
            .AfterMap((src, dest) =>
            {
                if (dest.Address == null)
                    dest.Address = new Address();
                dest.Address.BuildingNumber = src.BuildingNumber;
                dest.Address.City = src.City;
                dest.Address.Street = src.Street;

                if (dest.HealthRecord != null)
                {
                    dest.HealthRecord.Height = src.Height ?? 0;
                    dest.HealthRecord.Weight = src.Weight ?? 0;
                    if (!string.IsNullOrWhiteSpace(src.BloodType))
                        dest.HealthRecord.BloodType = src.BloodType!;
                    dest.HealthRecord.Note = src.Note;
                }
            });

        CreateMap<CreateMemberViewModel, Member>()
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => new Address()
            {
                BuildingNumber = src.BuildingNumber,
                Street = src.Street,
                City = src.City
            }))
            .ForMember(dest => dest.HealthRecord, opt => opt.MapFrom(src => src.HealthRecordViewModel));

        CreateMap<Member, MemberForDropDownListViewModel>();

    }


    private static Gender ParseGender(string? value)
        => Enum.TryParse<Gender>(value, true, out var parsed) ? parsed : Gender.Male;
}
