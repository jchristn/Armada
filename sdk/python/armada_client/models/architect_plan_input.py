from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_plan_mission_input import ArchitectPlanMissionInput


T = TypeVar("T", bound="ArchitectPlanInput")

_WIRE_NAMES = camel_names(
    "contractVersion",
    "requirements",
    "decisions",
    "missions",
)


@_attrs_define
class ArchitectPlanInput:
    """
    Attributes:
        contract_version (int | None | Unset):
        requirements (list[str] | Unset):
        decisions (list[str] | Unset):
        missions (list[ArchitectPlanMissionInput] | Unset):
    """

    contract_version: int | None | Unset = UNSET
    requirements: list[str] | Unset = UNSET
    decisions: list[str] | Unset = UNSET
    missions: list[ArchitectPlanMissionInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        contract_version: int | None | Unset
        if isinstance(self.contract_version, Unset):
            contract_version = UNSET
        else:
            contract_version = self.contract_version

        requirements: list[str] | Unset = UNSET
        if not isinstance(self.requirements, Unset):
            requirements = self.requirements

        decisions: list[str] | Unset = UNSET
        if not isinstance(self.decisions, Unset):
            decisions = self.decisions

        missions: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.missions, Unset):
            missions = []
            for missions_item_data in self.missions:
                missions_item = missions_item_data.to_dict()
                missions.append(missions_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if contract_version is not UNSET:
            field_dict["contractVersion"] = contract_version
        if requirements is not UNSET:
            field_dict["requirements"] = requirements
        if decisions is not UNSET:
            field_dict["decisions"] = decisions
        if missions is not UNSET:
            field_dict["missions"] = missions

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_plan_mission_input import ArchitectPlanMissionInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_contract_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        contract_version = _parse_contract_version(d.pop("contractVersion", UNSET))

        requirements = cast(list[str], d.pop("requirements", UNSET))

        decisions = cast(list[str], d.pop("decisions", UNSET))

        _missions = d.pop("missions", UNSET)
        missions: list[ArchitectPlanMissionInput] | Unset = UNSET
        if _missions is not UNSET:
            missions = []
            for missions_item_data in _missions:
                missions_item = ArchitectPlanMissionInput.from_dict(missions_item_data)

                missions.append(missions_item)

        architect_plan_input = cls(
            contract_version=contract_version,
            requirements=requirements,
            decisions=decisions,
            missions=missions,
        )

        architect_plan_input.additional_properties = d
        return architect_plan_input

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
