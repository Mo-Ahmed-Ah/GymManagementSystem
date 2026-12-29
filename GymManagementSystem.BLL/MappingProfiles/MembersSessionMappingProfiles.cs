using AutoMapper;
using GymManagementSystem.BLL.ViewModels.MemberSessionViewModel;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using GymManagementSystem.DAL.Models;

namespace GymManagementSystem.BLL.MappingProfiles;

public class MembersSessionMappingProfiles : Profile
{
    public MembersSessionMappingProfiles()
    {
        CreateMap<MemberSession, MemberSessionViewModel>()
            .ForMember(dest => dest.MemberName, opt => opt.MapFrom(src => src.Member.Name))
            .ForMember(dest => dest.BookingDate, opt => opt.MapFrom(src => GymManagementSystem.BLL.Common.BidiFormat.DateTime(src.CreatedAt)));
        CreateMap<CreateSessionBookingViewModel, MemberSession>();
    }
}
