from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.fleet_action_kind_enum import FleetActionKindEnum
from ..models.fleet_action_run_status_enum import FleetActionRunStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetActionRunStartResult")

_WIRE_NAMES = camel_names(
    "RunId",
    "Kind",
    "Status",
    "TargetCount",
    "Concurrency",
    "ActionId",
)


@_attrs_define
class FleetActionRunStartResult:
    """
    Attributes:
        run_id (str):
        kind (FleetActionKindEnum):
        status (FleetActionRunStatusEnum):
        target_count (int):
        concurrency (int):
        action_id (None | str | Unset):
    """

    run_id: str
    kind: FleetActionKindEnum
    status: FleetActionRunStatusEnum
    target_count: int
    concurrency: int
    action_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        run_id = self.run_id

        kind = self.kind.value

        status = self.status.value

        target_count = self.target_count

        concurrency = self.concurrency

        action_id: None | str | Unset
        if isinstance(self.action_id, Unset):
            action_id = UNSET
        else:
            action_id = self.action_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RunId": run_id,
                "Kind": kind,
                "Status": status,
                "TargetCount": target_count,
                "Concurrency": concurrency,
            }
        )
        if action_id is not UNSET:
            field_dict["ActionId"] = action_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        run_id = d.pop("RunId")

        kind = FleetActionKindEnum(d.pop("Kind"))

        status = FleetActionRunStatusEnum(d.pop("Status"))

        target_count = d.pop("TargetCount")

        concurrency = d.pop("Concurrency")

        def _parse_action_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_id = _parse_action_id(d.pop("ActionId", UNSET))

        fleet_action_run_start_result = cls(
            run_id=run_id,
            kind=kind,
            status=status,
            target_count=target_count,
            concurrency=concurrency,
            action_id=action_id,
        )

        fleet_action_run_start_result.additional_properties = d
        return fleet_action_run_start_result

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
