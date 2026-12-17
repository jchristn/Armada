from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_health_criterion_enum import VesselHealthCriterionEnum
from ..models.vessel_health_status_enum import VesselHealthStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselHealthFinding")

_WIRE_NAMES = camel_names(
    "Id",
    "VesselId",
    "Criterion",
    "Status",
    "EvaluatedUtc",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "DetailCode",
    "ValueA",
    "ValueB",
)


@_attrs_define
class VesselHealthFinding:
    """
    Attributes:
        id (str):
        vessel_id (str):
        criterion (VesselHealthCriterionEnum):
        status (VesselHealthStatusEnum):
        evaluated_utc (datetime.datetime):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        detail_code (None | str | Unset):
        value_a (int | None | Unset):
        value_b (int | None | Unset):
    """

    id: str
    vessel_id: str
    criterion: VesselHealthCriterionEnum
    status: VesselHealthStatusEnum
    evaluated_utc: datetime.datetime
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    detail_code: None | str | Unset = UNSET
    value_a: int | None | Unset = UNSET
    value_b: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        vessel_id = self.vessel_id

        criterion = self.criterion.value

        status = self.status.value

        evaluated_utc = utc_text(self.evaluated_utc)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        detail_code: None | str | Unset
        if isinstance(self.detail_code, Unset):
            detail_code = UNSET
        else:
            detail_code = self.detail_code

        value_a: int | None | Unset
        if isinstance(self.value_a, Unset):
            value_a = UNSET
        else:
            value_a = self.value_a

        value_b: int | None | Unset
        if isinstance(self.value_b, Unset):
            value_b = UNSET
        else:
            value_b = self.value_b

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "VesselId": vessel_id,
                "Criterion": criterion,
                "Status": status,
                "EvaluatedUtc": evaluated_utc,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if detail_code is not UNSET:
            field_dict["DetailCode"] = detail_code
        if value_a is not UNSET:
            field_dict["ValueA"] = value_a
        if value_b is not UNSET:
            field_dict["ValueB"] = value_b

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        vessel_id = d.pop("VesselId")

        criterion = VesselHealthCriterionEnum(d.pop("Criterion"))

        status = VesselHealthStatusEnum(d.pop("Status"))

        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_detail_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail_code = _parse_detail_code(d.pop("DetailCode", UNSET))

        def _parse_value_a(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        value_a = _parse_value_a(d.pop("ValueA", UNSET))

        def _parse_value_b(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        value_b = _parse_value_b(d.pop("ValueB", UNSET))

        vessel_health_finding = cls(
            id=id,
            vessel_id=vessel_id,
            criterion=criterion,
            status=status,
            evaluated_utc=evaluated_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            detail_code=detail_code,
            value_a=value_a,
            value_b=value_b,
        )

        vessel_health_finding.additional_properties = d
        return vessel_health_finding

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
