from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RoutingDataSettingsInput")

_WIRE_NAMES = camel_names(
    "RankByOutcomes",
    "SuggestTiers",
    "MinimumSamples",
    "HalfLifeDays",
)


@_attrs_define
class RoutingDataSettingsInput:
    """
    Attributes:
        rank_by_outcomes (bool | Unset):
        suggest_tiers (bool | Unset):
        minimum_samples (int | Unset):
        half_life_days (int | Unset):
    """

    rank_by_outcomes: bool | Unset = UNSET
    suggest_tiers: bool | Unset = UNSET
    minimum_samples: int | Unset = UNSET
    half_life_days: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rank_by_outcomes = self.rank_by_outcomes

        suggest_tiers = self.suggest_tiers

        minimum_samples = self.minimum_samples

        half_life_days = self.half_life_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if rank_by_outcomes is not UNSET:
            field_dict["RankByOutcomes"] = rank_by_outcomes
        if suggest_tiers is not UNSET:
            field_dict["SuggestTiers"] = suggest_tiers
        if minimum_samples is not UNSET:
            field_dict["MinimumSamples"] = minimum_samples
        if half_life_days is not UNSET:
            field_dict["HalfLifeDays"] = half_life_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rank_by_outcomes = d.pop("RankByOutcomes", UNSET)

        suggest_tiers = d.pop("SuggestTiers", UNSET)

        minimum_samples = d.pop("MinimumSamples", UNSET)

        half_life_days = d.pop("HalfLifeDays", UNSET)

        routing_data_settings_input = cls(
            rank_by_outcomes=rank_by_outcomes,
            suggest_tiers=suggest_tiers,
            minimum_samples=minimum_samples,
            half_life_days=half_life_days,
        )

        routing_data_settings_input.additional_properties = d
        return routing_data_settings_input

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
