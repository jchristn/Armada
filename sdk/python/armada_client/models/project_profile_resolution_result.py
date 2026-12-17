from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.project_profile_resolution_mode_enum import ProjectProfileResolutionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.project_profile import ProjectProfile


T = TypeVar("T", bound="ProjectProfileResolutionResult")

_WIRE_NAMES = camel_names(
    "Mode",
    "Profile",
)


@_attrs_define
class ProjectProfileResolutionResult:
    """
    Attributes:
        mode (ProjectProfileResolutionModeEnum):
        profile (None | ProjectProfile | Unset):
    """

    mode: ProjectProfileResolutionModeEnum
    profile: None | ProjectProfile | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.project_profile import ProjectProfile  # noqa: PLC0415

        mode = self.mode.value

        profile: dict[str, Any] | None | Unset
        if isinstance(self.profile, Unset):
            profile = UNSET
        elif isinstance(self.profile, ProjectProfile):
            profile = self.profile.to_dict()
        else:
            profile = self.profile

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Mode": mode,
            }
        )
        if profile is not UNSET:
            field_dict["Profile"] = profile

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.project_profile import ProjectProfile  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mode = ProjectProfileResolutionModeEnum(d.pop("Mode"))

        def _parse_profile(data: object) -> None | ProjectProfile | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                profile_type_0 = ProjectProfile.from_dict(data)

                return profile_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ProjectProfile | Unset, data)

        profile = _parse_profile(d.pop("Profile", UNSET))

        project_profile_resolution_result = cls(
            mode=mode,
            profile=profile,
        )

        project_profile_resolution_result.additional_properties = d
        return project_profile_resolution_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
