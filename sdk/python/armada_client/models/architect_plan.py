from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_plan_mission import ArchitectPlanMission


T = TypeVar("T", bound="ArchitectPlan")

_WIRE_NAMES = camel_names(
    "requirements",
    "decisions",
    "missions",
    "contractVersion",
)


@_attrs_define
class ArchitectPlan:
    """
    Attributes:
        requirements (list[str]):
        decisions (list[str]):
        missions (list[ArchitectPlanMission]):
        contract_version (int | None | Unset):
    """

    requirements: list[str]
    decisions: list[str]
    missions: list[ArchitectPlanMission]
    contract_version: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        requirements = self.requirements

        decisions = self.decisions

        missions = []
        for missions_item_data in self.missions:
            missions_item = missions_item_data.to_dict()
            missions.append(missions_item)

        contract_version: int | None | Unset
        if isinstance(self.contract_version, Unset):
            contract_version = UNSET
        else:
            contract_version = self.contract_version

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "requirements": requirements,
                "decisions": decisions,
                "missions": missions,
            }
        )
        if contract_version is not UNSET:
            field_dict["contractVersion"] = contract_version

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_plan_mission import ArchitectPlanMission  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        requirements = cast(list[str], d.pop("requirements"))

        decisions = cast(list[str], d.pop("decisions"))

        missions = []
        _missions = d.pop("missions")
        for missions_item_data in _missions:
            missions_item = ArchitectPlanMission.from_dict(missions_item_data)

            missions.append(missions_item)

        def _parse_contract_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        contract_version = _parse_contract_version(d.pop("contractVersion", UNSET))

        architect_plan = cls(
            requirements=requirements,
            decisions=decisions,
            missions=missions,
            contract_version=contract_version,
        )

        architect_plan.additional_properties = d
        return architect_plan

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
