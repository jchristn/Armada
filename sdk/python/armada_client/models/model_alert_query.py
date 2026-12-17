from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.model_alert_status_enum import ModelAlertStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelAlertQuery")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Status",
    "ProfileId",
    "Employee",
    "Duty",
    "IncludeIgnored",
    "NotIgnoredAtUtc",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class ModelAlertQuery:
    """
    Attributes:
        tenant_id (None | str | Unset):
        status (ModelAlertStatusEnum | None | Unset):
        profile_id (None | str | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        include_ignored (bool | Unset):
        not_ignored_at_utc (datetime.datetime | None | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    status: ModelAlertStatusEnum | None | Unset = UNSET
    profile_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    include_ignored: bool | Unset = UNSET
    not_ignored_at_utc: datetime.datetime | None | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, ModelAlertStatusEnum):
            status = self.status.value
        else:
            status = self.status

        profile_id: None | str | Unset
        if isinstance(self.profile_id, Unset):
            profile_id = UNSET
        else:
            profile_id = self.profile_id

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        include_ignored = self.include_ignored

        not_ignored_at_utc: None | str | Unset
        if isinstance(self.not_ignored_at_utc, Unset):
            not_ignored_at_utc = UNSET
        elif isinstance(self.not_ignored_at_utc, datetime.datetime):
            not_ignored_at_utc = utc_text(self.not_ignored_at_utc)
        else:
            not_ignored_at_utc = self.not_ignored_at_utc

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if status is not UNSET:
            field_dict["Status"] = status
        if profile_id is not UNSET:
            field_dict["ProfileId"] = profile_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if include_ignored is not UNSET:
            field_dict["IncludeIgnored"] = include_ignored
        if not_ignored_at_utc is not UNSET:
            field_dict["NotIgnoredAtUtc"] = not_ignored_at_utc
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_status(data: object) -> ModelAlertStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = ModelAlertStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelAlertStatusEnum | None | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        profile_id = _parse_profile_id(d.pop("ProfileId", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        include_ignored = d.pop("IncludeIgnored", UNSET)

        def _parse_not_ignored_at_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                not_ignored_at_utc_type_0 = datetime.datetime.fromisoformat(data)

                return not_ignored_at_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        not_ignored_at_utc = _parse_not_ignored_at_utc(d.pop("NotIgnoredAtUtc", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        model_alert_query = cls(
            tenant_id=tenant_id,
            status=status,
            profile_id=profile_id,
            employee=employee,
            duty=duty,
            include_ignored=include_ignored,
            not_ignored_at_utc=not_ignored_at_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        model_alert_query.additional_properties = d
        return model_alert_query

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
