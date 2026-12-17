from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselImportFleetRecommendation")

_WIRE_NAMES = camel_names(
    "Id",
    "BatchId",
    "Name",
    "SortOrder",
    "VesselIds",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Description",
    "Rationale",
    "AppliedFleetId",
)


@_attrs_define
class VesselImportFleetRecommendation:
    """
    Attributes:
        id (str):
        batch_id (str):
        name (str):
        sort_order (int):
        vessel_ids (list[str]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        description (None | str | Unset):
        rationale (None | str | Unset):
        applied_fleet_id (None | str | Unset):
    """

    id: str
    batch_id: str
    name: str
    sort_order: int
    vessel_ids: list[str]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    rationale: None | str | Unset = UNSET
    applied_fleet_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        batch_id = self.batch_id

        name = self.name

        sort_order = self.sort_order

        vessel_ids = self.vessel_ids

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        rationale: None | str | Unset
        if isinstance(self.rationale, Unset):
            rationale = UNSET
        else:
            rationale = self.rationale

        applied_fleet_id: None | str | Unset
        if isinstance(self.applied_fleet_id, Unset):
            applied_fleet_id = UNSET
        else:
            applied_fleet_id = self.applied_fleet_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "BatchId": batch_id,
                "Name": name,
                "SortOrder": sort_order,
                "VesselIds": vessel_ids,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if description is not UNSET:
            field_dict["Description"] = description
        if rationale is not UNSET:
            field_dict["Rationale"] = rationale
        if applied_fleet_id is not UNSET:
            field_dict["AppliedFleetId"] = applied_fleet_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        batch_id = d.pop("BatchId")

        name = d.pop("Name")

        sort_order = d.pop("SortOrder")

        vessel_ids = cast(list[str], d.pop("VesselIds"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_rationale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rationale = _parse_rationale(d.pop("Rationale", UNSET))

        def _parse_applied_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        applied_fleet_id = _parse_applied_fleet_id(d.pop("AppliedFleetId", UNSET))

        vessel_import_fleet_recommendation = cls(
            id=id,
            batch_id=batch_id,
            name=name,
            sort_order=sort_order,
            vessel_ids=vessel_ids,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            description=description,
            rationale=rationale,
            applied_fleet_id=applied_fleet_id,
        )

        vessel_import_fleet_recommendation.additional_properties = d
        return vessel_import_fleet_recommendation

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
