from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_card_capabilities import AgentCardCapabilities
    from ..models.agent_card_interface import AgentCardInterface
    from ..models.agent_card_provider import AgentCardProvider
    from ..models.agent_card_skill import AgentCardSkill


T = TypeVar("T", bound="AgentCard")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "SupportedInterfaces",
    "Version",
    "Capabilities",
    "DefaultInputModes",
    "DefaultOutputModes",
    "Skills",
    "Provider",
    "DocumentationUrl",
    "IconUrl",
)


@_attrs_define
class AgentCard:
    """
    Attributes:
        name (str):
        description (str):
        supported_interfaces (list[AgentCardInterface]):
        version (str):
        capabilities (AgentCardCapabilities):
        default_input_modes (list[str]):
        default_output_modes (list[str]):
        skills (list[AgentCardSkill]):
        provider (AgentCardProvider | None | Unset):
        documentation_url (None | str | Unset):
        icon_url (None | str | Unset):
    """

    name: str
    description: str
    supported_interfaces: list[AgentCardInterface]
    version: str
    capabilities: AgentCardCapabilities
    default_input_modes: list[str]
    default_output_modes: list[str]
    skills: list[AgentCardSkill]
    provider: AgentCardProvider | None | Unset = UNSET
    documentation_url: None | str | Unset = UNSET
    icon_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.agent_card_provider import AgentCardProvider  # noqa: PLC0415

        name = self.name

        description = self.description

        supported_interfaces = []
        for supported_interfaces_item_data in self.supported_interfaces:
            supported_interfaces_item = supported_interfaces_item_data.to_dict()
            supported_interfaces.append(supported_interfaces_item)

        version = self.version

        capabilities = self.capabilities.to_dict()

        default_input_modes = self.default_input_modes

        default_output_modes = self.default_output_modes

        skills = []
        for skills_item_data in self.skills:
            skills_item = skills_item_data.to_dict()
            skills.append(skills_item)

        provider: dict[str, Any] | None | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        elif isinstance(self.provider, AgentCardProvider):
            provider = self.provider.to_dict()
        else:
            provider = self.provider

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Description": description,
                "SupportedInterfaces": supported_interfaces,
                "Version": version,
                "Capabilities": capabilities,
                "DefaultInputModes": default_input_modes,
                "DefaultOutputModes": default_output_modes,
                "Skills": skills,
            }
        )
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if documentation_url is not UNSET:
            field_dict["DocumentationUrl"] = documentation_url
        if icon_url is not UNSET:
            field_dict["IconUrl"] = icon_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_card_capabilities import AgentCardCapabilities  # noqa: PLC0415
        from ..models.agent_card_interface import AgentCardInterface  # noqa: PLC0415
        from ..models.agent_card_provider import AgentCardProvider  # noqa: PLC0415
        from ..models.agent_card_skill import AgentCardSkill  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        description = d.pop("Description")

        supported_interfaces = []
        _supported_interfaces = d.pop("SupportedInterfaces")
        for supported_interfaces_item_data in _supported_interfaces:
            supported_interfaces_item = AgentCardInterface.from_dict(supported_interfaces_item_data)

            supported_interfaces.append(supported_interfaces_item)

        version = d.pop("Version")

        capabilities = AgentCardCapabilities.from_dict(d.pop("Capabilities"))

        default_input_modes = cast(list[str], d.pop("DefaultInputModes"))

        default_output_modes = cast(list[str], d.pop("DefaultOutputModes"))

        skills = []
        _skills = d.pop("Skills")
        for skills_item_data in _skills:
            skills_item = AgentCardSkill.from_dict(skills_item_data)

            skills.append(skills_item)

        def _parse_provider(data: object) -> AgentCardProvider | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                provider_type_0 = AgentCardProvider.from_dict(data)

                return provider_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentCardProvider | None | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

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

        agent_card = cls(
            name=name,
            description=description,
            supported_interfaces=supported_interfaces,
            version=version,
            capabilities=capabilities,
            default_input_modes=default_input_modes,
            default_output_modes=default_output_modes,
            skills=skills,
            provider=provider,
            documentation_url=documentation_url,
            icon_url=icon_url,
        )

        agent_card.additional_properties = d
        return agent_card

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
