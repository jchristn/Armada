from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_profile_measured_count import ModelProfileMeasuredCount
    from ..models.model_profile_measured_employee import ModelProfileMeasuredEmployee


T = TypeVar("T", bound="ModelProfileMeasured")

_WIRE_NAMES = camel_names(
    "RunId",
    "RevisionId",
    "MeasuredUtc",
    "PackIds",
    "Probes",
    "Employees",
    "BatteryRunId",
)


@_attrs_define
class ModelProfileMeasured:
    """
    Attributes:
        run_id (str):
        revision_id (str):
        measured_utc (datetime.datetime):
        pack_ids (list[str]):
        probes (list[ModelProfileMeasuredCount]):
        employees (list[ModelProfileMeasuredEmployee]):
        battery_run_id (None | str | Unset):
    """

    run_id: str
    revision_id: str
    measured_utc: datetime.datetime
    pack_ids: list[str]
    probes: list[ModelProfileMeasuredCount]
    employees: list[ModelProfileMeasuredEmployee]
    battery_run_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        run_id = self.run_id

        revision_id = self.revision_id

        measured_utc = utc_text(self.measured_utc)

        pack_ids = self.pack_ids

        probes = []
        for probes_item_data in self.probes:
            probes_item = probes_item_data.to_dict()
            probes.append(probes_item)

        employees = []
        for employees_item_data in self.employees:
            employees_item = employees_item_data.to_dict()
            employees.append(employees_item)

        battery_run_id: None | str | Unset
        if isinstance(self.battery_run_id, Unset):
            battery_run_id = UNSET
        else:
            battery_run_id = self.battery_run_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RunId": run_id,
                "RevisionId": revision_id,
                "MeasuredUtc": measured_utc,
                "PackIds": pack_ids,
                "Probes": probes,
                "Employees": employees,
            }
        )
        if battery_run_id is not UNSET:
            field_dict["BatteryRunId"] = battery_run_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_profile_measured_count import ModelProfileMeasuredCount  # noqa: PLC0415
        from ..models.model_profile_measured_employee import ModelProfileMeasuredEmployee  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        run_id = d.pop("RunId")

        revision_id = d.pop("RevisionId")

        measured_utc = datetime.datetime.fromisoformat(d.pop("MeasuredUtc"))

        pack_ids = cast(list[str], d.pop("PackIds"))

        probes = []
        _probes = d.pop("Probes")
        for probes_item_data in _probes:
            probes_item = ModelProfileMeasuredCount.from_dict(probes_item_data)

            probes.append(probes_item)

        employees = []
        _employees = d.pop("Employees")
        for employees_item_data in _employees:
            employees_item = ModelProfileMeasuredEmployee.from_dict(employees_item_data)

            employees.append(employees_item)

        def _parse_battery_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        battery_run_id = _parse_battery_run_id(d.pop("BatteryRunId", UNSET))

        model_profile_measured = cls(
            run_id=run_id,
            revision_id=revision_id,
            measured_utc=measured_utc,
            pack_ids=pack_ids,
            probes=probes,
            employees=employees,
            battery_run_id=battery_run_id,
        )

        model_profile_measured.additional_properties = d
        return model_profile_measured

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
