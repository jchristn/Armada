from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_self_healable_enum import BlackBoxSelfHealableEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxFixtureResilience")

_WIRE_NAMES = camel_names(
    "InScope",
    "SelfHealable",
    "ProposalContains",
    "SelfHealingContains",
    "RecommendationId",
)


@_attrs_define
class BlackBoxFixtureResilience:
    """
    Attributes:
        in_scope (bool):
        self_healable (BlackBoxSelfHealableEnum):
        proposal_contains (None | str | Unset):
        self_healing_contains (None | str | Unset):
        recommendation_id (None | str | Unset):
    """

    in_scope: bool
    self_healable: BlackBoxSelfHealableEnum
    proposal_contains: None | str | Unset = UNSET
    self_healing_contains: None | str | Unset = UNSET
    recommendation_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        in_scope = self.in_scope

        self_healable = self.self_healable.value

        proposal_contains: None | str | Unset
        if isinstance(self.proposal_contains, Unset):
            proposal_contains = UNSET
        else:
            proposal_contains = self.proposal_contains

        self_healing_contains: None | str | Unset
        if isinstance(self.self_healing_contains, Unset):
            self_healing_contains = UNSET
        else:
            self_healing_contains = self.self_healing_contains

        recommendation_id: None | str | Unset
        if isinstance(self.recommendation_id, Unset):
            recommendation_id = UNSET
        else:
            recommendation_id = self.recommendation_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "InScope": in_scope,
                "SelfHealable": self_healable,
            }
        )
        if proposal_contains is not UNSET:
            field_dict["ProposalContains"] = proposal_contains
        if self_healing_contains is not UNSET:
            field_dict["SelfHealingContains"] = self_healing_contains
        if recommendation_id is not UNSET:
            field_dict["RecommendationId"] = recommendation_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        in_scope = d.pop("InScope")

        self_healable = BlackBoxSelfHealableEnum(d.pop("SelfHealable"))

        def _parse_proposal_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_contains = _parse_proposal_contains(d.pop("ProposalContains", UNSET))

        def _parse_self_healing_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        self_healing_contains = _parse_self_healing_contains(d.pop("SelfHealingContains", UNSET))

        def _parse_recommendation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recommendation_id = _parse_recommendation_id(d.pop("RecommendationId", UNSET))

        black_box_fixture_resilience = cls(
            in_scope=in_scope,
            self_healable=self_healable,
            proposal_contains=proposal_contains,
            self_healing_contains=self_healing_contains,
            recommendation_id=recommendation_id,
        )

        black_box_fixture_resilience.additional_properties = d
        return black_box_fixture_resilience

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
