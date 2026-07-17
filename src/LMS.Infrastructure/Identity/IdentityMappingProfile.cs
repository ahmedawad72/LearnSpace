using AutoMapper;
using LMS.Application.Abstractions;
using LMS.Domain.Entities;
using LMS.Shared.Contracts;

namespace LMS.Infrastructure.Identity;

public sealed class IdentityMappingProfile : Profile
{
    public IdentityMappingProfile()
    {
        CreateMap<RegisterRequest, Student>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.CreatedUtc, options => options.Ignore())
            .ForMember(destination => destination.IdentityUserId, options => options.Ignore());

        CreateMap<RegisterRequest, Tutor>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.CreatedUtc, options => options.Ignore())
            .ForMember(destination => destination.IdentityUserId, options => options.Ignore());

        CreateMap<AuthenticationResult, TokenResponse>()
            .ForCtorParam(nameof(TokenResponse.AccessToken), options => options.MapFrom(source => source.Jwt.AccessToken))
            .ForCtorParam(nameof(TokenResponse.ExpiresUtc), options => options.MapFrom(source => source.Jwt.ExpiresUtc));
    }
}
