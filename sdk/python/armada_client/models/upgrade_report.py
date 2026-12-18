from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.upgrade_report_status_enum import UpgradeReportStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.upgrade_report_detail import UpgradeReportDetail


T = TypeVar("T", bound="UpgradeReport")

_WIRE_NAMES = camel_names(
    "Id",
    "Status",
    "StartedUtc",
    "Detail",
    "FromSchemaVersion",
    "ToSchemaVersion",
    "FromProductVersion",
    "ToProductVersion",
    "FailureReason",
    "CompletedUtc",
)


@_attrs_define
class UpgradeReport:
    """
    Attributes:
        id (str):
        status (UpgradeReportStatusEnum):
        started_utc (datetime.datetime):
        detail (UpgradeReportDetail):
        from_schema_version (int | None | Unset):
        to_schema_version (int | None | Unset):
        from_product_version (None | str | Unset):
        to_product_version (None | str | Unset):
        failure_reason (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    status: UpgradeReportStatusEnum
    started_utc: datetime.datetime
    detail: UpgradeReportDetail
    from_schema_version: int | None | Unset = UNSET
    to_schema_version: int | None | Unset = UNSET
    from_product_version: None | str | Unset = UNSET
    to_product_version: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        status = self.status.value

        started_utc = utc_text(self.started_utc)

        detail = self.detail.to_dict()

        from_schema_version: int | None | Unset
        if isinstance(self.from_schema_version, Unset):
            from_schema_version = UNSET
        else:
            from_schema_version = self.from_schema_version

        to_schema_version: int | None | Unset
        if isinstance(self.to_schema_version, Unset):
            to_schema_version = UNSET
        else:
            to_schema_version = self.to_schema_version

        from_product_version: None | str | Unset
        if isinstance(self.from_product_version, Unset):
            from_product_version = UNSET
        else:
            from_product_version = self.from_product_version

        to_product_version: None | str | Unset
        if isinstance(self.to_product_version, Unset):
            to_product_version = UNSET
        else:
            to_product_version = self.to_product_version

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Status": status,
                "StartedUtc": started_utc,
                "Detail": detail,
            }
        )
        if from_schema_version is not UNSET:
            field_dict["FromSchemaVersion"] = from_schema_version
        if to_schema_version is not UNSET:
            field_dict["ToSchemaVersion"] = to_schema_version
        if from_product_version is not UNSET:
            field_dict["FromProductVersion"] = from_product_version
        if to_product_version is not UNSET:
            field_dict["ToProductVersion"] = to_product_version
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.upgrade_report_detail import UpgradeReportDetail  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        status = UpgradeReportStatusEnum(d.pop("Status"))

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        detail = UpgradeReportDetail.from_dict(d.pop("Detail"))

        def _parse_from_schema_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        from_schema_version = _parse_from_schema_version(d.pop("FromSchemaVersion", UNSET))

        def _parse_to_schema_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        to_schema_version = _parse_to_schema_version(d.pop("ToSchemaVersion", UNSET))

        def _parse_from_product_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_product_version = _parse_from_product_version(d.pop("FromProductVersion", UNSET))

        def _parse_to_product_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_product_version = _parse_to_product_version(d.pop("ToProductVersion", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        upgrade_report = cls(
            id=id,
            status=status,
            started_utc=started_utc,
            detail=detail,
            from_schema_version=from_schema_version,
            to_schema_version=to_schema_version,
            from_product_version=from_product_version,
            to_product_version=to_product_version,
            failure_reason=failure_reason,
            completed_utc=completed_utc,
        )

        upgrade_report.additional_properties = d
        return upgrade_report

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
