from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReviewerBatteryRequest")

_WIRE_NAMES = camel_names(
    "Employees",
    "CaptainIds",
    "Packs",
    "RunCount",
    "CreateFixtureVessel",
    "Preview",
)


@_attrs_define
class ReviewerBatteryRequest:
    """
    Attributes:
        employees (list[str] | Unset):
        captain_ids (list[str] | Unset):
        packs (list[str] | Unset):
        run_count (int | None | Unset):
        create_fixture_vessel (bool | Unset):
        preview (bool | Unset):
    """

    employees: list[str] | Unset = UNSET
    captain_ids: list[str] | Unset = UNSET
    packs: list[str] | Unset = UNSET
    run_count: int | None | Unset = UNSET
    create_fixture_vessel: bool | Unset = UNSET
    preview: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employees: list[str] | Unset = UNSET
        if not isinstance(self.employees, Unset):
            employees = self.employees

        captain_ids: list[str] | Unset = UNSET
        if not isinstance(self.captain_ids, Unset):
            captain_ids = self.captain_ids

        packs: list[str] | Unset = UNSET
        if not isinstance(self.packs, Unset):
            packs = self.packs

        run_count: int | None | Unset
        if isinstance(self.run_count, Unset):
            run_count = UNSET
        else:
            run_count = self.run_count

        create_fixture_vessel = self.create_fixture_vessel

        preview = self.preview

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employees is not UNSET:
            field_dict["Employees"] = employees
        if captain_ids is not UNSET:
            field_dict["CaptainIds"] = captain_ids
        if packs is not UNSET:
            field_dict["Packs"] = packs
        if run_count is not UNSET:
            field_dict["RunCount"] = run_count
        if create_fixture_vessel is not UNSET:
            field_dict["CreateFixtureVessel"] = create_fixture_vessel
        if preview is not UNSET:
            field_dict["Preview"] = preview

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employees = cast(list[str], d.pop("Employees", UNSET))

        captain_ids = cast(list[str], d.pop("CaptainIds", UNSET))

        packs = cast(list[str], d.pop("Packs", UNSET))

        def _parse_run_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        run_count = _parse_run_count(d.pop("RunCount", UNSET))

        create_fixture_vessel = d.pop("CreateFixtureVessel", UNSET)

        preview = d.pop("Preview", UNSET)

        reviewer_battery_request = cls(
            employees=employees,
            captain_ids=captain_ids,
            packs=packs,
            run_count=run_count,
            create_fixture_vessel=create_fixture_vessel,
            preview=preview,
        )

        reviewer_battery_request.additional_properties = d
        return reviewer_battery_request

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
