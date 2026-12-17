from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..wire import camel_names

T = TypeVar("T", bound="UsageSelectionCapabilities")

_WIRE_NAMES = camel_names(
    "Strategies",
    "ObserveAvailable",
    "EnforcementAvailable",
    "AppliedLive",
    "EnvironmentOverride",
    "Source",
)


@_attrs_define
class UsageSelectionCapabilities:
    """
    Attributes:
        strategies (list[CaptainSelectionStrategyEnum]):
        observe_available (bool):
        enforcement_available (bool):
        applied_live (bool):
        environment_override (bool):
        source (str):
    """

    strategies: list[CaptainSelectionStrategyEnum]
    observe_available: bool
    enforcement_available: bool
    applied_live: bool
    environment_override: bool
    source: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        strategies = []
        for strategies_item_data in self.strategies:
            strategies_item = strategies_item_data.value
            strategies.append(strategies_item)

        observe_available = self.observe_available

        enforcement_available = self.enforcement_available

        applied_live = self.applied_live

        environment_override = self.environment_override

        source = self.source

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Strategies": strategies,
                "ObserveAvailable": observe_available,
                "EnforcementAvailable": enforcement_available,
                "AppliedLive": applied_live,
                "EnvironmentOverride": environment_override,
                "Source": source,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        strategies = []
        _strategies = d.pop("Strategies")
        for strategies_item_data in _strategies:
            strategies_item = CaptainSelectionStrategyEnum(strategies_item_data)

            strategies.append(strategies_item)

        observe_available = d.pop("ObserveAvailable")

        enforcement_available = d.pop("EnforcementAvailable")

        applied_live = d.pop("AppliedLive")

        environment_override = d.pop("EnvironmentOverride")

        source = d.pop("Source")

        usage_selection_capabilities = cls(
            strategies=strategies,
            observe_available=observe_available,
            enforcement_available=enforcement_available,
            applied_live=applied_live,
            environment_override=environment_override,
            source=source,
        )

        usage_selection_capabilities.additional_properties = d
        return usage_selection_capabilities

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
