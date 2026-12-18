from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_card_skill_override_input import AgentCardSkillOverrideInput


T = TypeVar("T", bound="AgentCardOverridesInput")

_WIRE_NAMES = camel_names(
    "Description",
    "DocumentationUrl",
    "IconUrl",
    "ProviderOrganization",
    "ProviderUrl",
    "DefaultInputModes",
    "DefaultOutputModes",
    "Skills",
)


@_attrs_define
class AgentCardOverridesInput:
    """
    Attributes:
        description (None | str | Unset):
        documentation_url (None | str | Unset):
        icon_url (None | str | Unset):
        provider_organization (None | str | Unset):
        provider_url (None | str | Unset):
        default_input_modes (list[str] | None | Unset):
        default_output_modes (list[str] | None | Unset):
        skills (list[AgentCardSkillOverrideInput] | Unset):
    """

    description: None | str | Unset = UNSET
    documentation_url: None | str | Unset = UNSET
    icon_url: None | str | Unset = UNSET
    provider_organization: None | str | Unset = UNSET
    provider_url: None | str | Unset = UNSET
    default_input_modes: list[str] | None | Unset = UNSET
    default_output_modes: list[str] | None | Unset = UNSET
    skills: list[AgentCardSkillOverrideInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        documentation_url: None | str | Unset
        if isinstance(self.documentation_url, Unset):
            documentation_url = UNSET
        else:
            documentation_url = self.documentation_url

        icon_url: None | str | Unset
        if isinstance(self.icon_url, Unset):
            icon_url = UNSET
        else:
            icon_url = self.icon_url

        provider_organization: None | str | Unset
        if isinstance(self.provider_organization, Unset):
            provider_organization = UNSET
        else:
            provider_organization = self.provider_organization

        provider_url: None | str | Unset
        if isinstance(self.provider_url, Unset):
            provider_url = UNSET
        else:
            provider_url = self.provider_url

        default_input_modes: list[str] | None | Unset
        if isinstance(self.default_input_modes, Unset):
            default_input_modes = UNSET
        elif isinstance(self.default_input_modes, list):
            default_input_modes = self.default_input_modes

        else:
            default_input_modes = self.default_input_modes

        default_output_modes: list[str] | None | Unset
        if isinstance(self.default_output_modes, Unset):
            default_output_modes = UNSET
        elif isinstance(self.default_output_modes, list):
            default_output_modes = self.default_output_modes

        else:
            default_output_modes = self.default_output_modes

        skills: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.skills, Unset):
            skills = []
            for skills_item_data in self.skills:
                skills_item = skills_item_data.to_dict()
                skills.append(skills_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if description is not UNSET:
            field_dict["Description"] = description
        if documentation_url is not UNSET:
            field_dict["DocumentationUrl"] = documentation_url
        if icon_url is not UNSET:
            field_dict["IconUrl"] = icon_url
        if provider_organization is not UNSET:
            field_dict["ProviderOrganization"] = provider_organization
        if provider_url is not UNSET:
            field_dict["ProviderUrl"] = provider_url
        if default_input_modes is not UNSET:
            field_dict["DefaultInputModes"] = default_input_modes
        if default_output_modes is not UNSET:
            field_dict["DefaultOutputModes"] = default_output_modes
        if skills is not UNSET:
            field_dict["Skills"] = skills

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_card_skill_override_input import AgentCardSkillOverrideInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_documentation_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        documentation_url = _parse_documentation_url(d.pop("DocumentationUrl", UNSET))

        def _parse_icon_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        icon_url = _parse_icon_url(d.pop("IconUrl", UNSET))

        def _parse_provider_organization(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider_organization = _parse_provider_organization(d.pop("ProviderOrganization", UNSET))

        def _parse_provider_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider_url = _parse_provider_url(d.pop("ProviderUrl", UNSET))

        def _parse_default_input_modes(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                default_input_modes_type_0 = cast(list[str], data)

                return default_input_modes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        default_input_modes = _parse_default_input_modes(d.pop("DefaultInputModes", UNSET))

        def _parse_default_output_modes(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                default_output_modes_type_0 = cast(list[str], data)

                return default_output_modes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        default_output_modes = _parse_default_output_modes(d.pop("DefaultOutputModes", UNSET))

        _skills = d.pop("Skills", UNSET)
        skills: list[AgentCardSkillOverrideInput] | Unset = UNSET
        if _skills is not UNSET:
            skills = []
            for skills_item_data in _skills:
                skills_item = AgentCardSkillOverrideInput.from_dict(skills_item_data)

                skills.append(skills_item)

        agent_card_overrides_input = cls(
            description=description,
            documentation_url=documentation_url,
            icon_url=icon_url,
            provider_organization=provider_organization,
            provider_url=provider_url,
            default_input_modes=default_input_modes,
            default_output_modes=default_output_modes,
            skills=skills,
        )

        agent_card_overrides_input.additional_properties = d
        return agent_card_overrides_input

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
