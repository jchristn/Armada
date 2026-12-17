from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.usage_snapshot_status_enum import UsageSnapshotStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsageQueryInput")

_WIRE_NAMES = camel_names(
    "Window",
    "Model",
    "Metric",
    "GroupBy",
    "BucketMinutes",
    "SortBy",
    "SortDirection",
    "TenantId",
    "CaptainId",
    "CaptainIds",
    "HostId",
    "HarborId",
    "Runtime",
    "Provider",
    "AccountKey",
    "FromUtc",
    "ToUtc",
    "Status",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class UsageQueryInput:
    """
    Attributes:
        window (None | str | Unset):
        model (None | str | Unset):
        metric (str | Unset):
        group_by (str | Unset):
        bucket_minutes (int | Unset):
        sort_by (str | Unset):
        sort_direction (str | Unset):
        tenant_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_ids (list[str] | None | Unset):
        host_id (None | str | Unset):
        harbor_id (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        provider (None | str | Unset):
        account_key (None | str | Unset):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        status (None | Unset | UsageSnapshotStatusEnum):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    window: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    metric: str | Unset = UNSET
    group_by: str | Unset = UNSET
    bucket_minutes: int | Unset = UNSET
    sort_by: str | Unset = UNSET
    sort_direction: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_ids: list[str] | None | Unset = UNSET
    host_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    provider: None | str | Unset = UNSET
    account_key: None | str | Unset = UNSET
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    status: None | Unset | UsageSnapshotStatusEnum = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        window: None | str | Unset
        if isinstance(self.window, Unset):
            window = UNSET
        else:
            window = self.window

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        metric = self.metric

        group_by = self.group_by

        bucket_minutes = self.bucket_minutes

        sort_by = self.sort_by

        sort_direction = self.sort_direction

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_ids: list[str] | None | Unset
        if isinstance(self.captain_ids, Unset):
            captain_ids = UNSET
        elif isinstance(self.captain_ids, list):
            captain_ids = self.captain_ids

        else:
            captain_ids = self.captain_ids

        host_id: None | str | Unset
        if isinstance(self.host_id, Unset):
            host_id = UNSET
        else:
            host_id = self.host_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        else:
            provider = self.provider

        account_key: None | str | Unset
        if isinstance(self.account_key, Unset):
            account_key = UNSET
        else:
            account_key = self.account_key

        from_utc: None | str | Unset
        if isinstance(self.from_utc, Unset):
            from_utc = UNSET
        elif isinstance(self.from_utc, datetime.datetime):
            from_utc = utc_text(self.from_utc)
        else:
            from_utc = self.from_utc

        to_utc: None | str | Unset
        if isinstance(self.to_utc, Unset):
            to_utc = UNSET
        elif isinstance(self.to_utc, datetime.datetime):
            to_utc = utc_text(self.to_utc)
        else:
            to_utc = self.to_utc

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, UsageSnapshotStatusEnum):
            status = self.status.value
        else:
            status = self.status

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
        if window is not UNSET:
            field_dict["Window"] = window
        if model is not UNSET:
            field_dict["Model"] = model
        if metric is not UNSET:
            field_dict["Metric"] = metric
        if group_by is not UNSET:
            field_dict["GroupBy"] = group_by
        if bucket_minutes is not UNSET:
            field_dict["BucketMinutes"] = bucket_minutes
        if sort_by is not UNSET:
            field_dict["SortBy"] = sort_by
        if sort_direction is not UNSET:
            field_dict["SortDirection"] = sort_direction
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_ids is not UNSET:
            field_dict["CaptainIds"] = captain_ids
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if account_key is not UNSET:
            field_dict["AccountKey"] = account_key
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
        if status is not UNSET:
            field_dict["Status"] = status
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

        def _parse_window(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        window = _parse_window(d.pop("Window", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        metric = d.pop("Metric", UNSET)

        group_by = d.pop("GroupBy", UNSET)

        bucket_minutes = d.pop("BucketMinutes", UNSET)

        sort_by = d.pop("SortBy", UNSET)

        sort_direction = d.pop("SortDirection", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_ids_type_0 = cast(list[str], data)

                return captain_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        captain_ids = _parse_captain_ids(d.pop("CaptainIds", UNSET))

        def _parse_host_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_id = _parse_host_id(d.pop("HostId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_runtime(data: object) -> AgentRuntimeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_type_0 = AgentRuntimeEnum(data)

                return runtime_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentRuntimeEnum | None | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_account_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_key = _parse_account_key(d.pop("AccountKey", UNSET))

        def _parse_from_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_utc_type_0 = datetime.datetime.fromisoformat(data)

                return from_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        from_utc = _parse_from_utc(d.pop("FromUtc", UNSET))

        def _parse_to_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_utc_type_0 = datetime.datetime.fromisoformat(data)

                return to_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        to_utc = _parse_to_utc(d.pop("ToUtc", UNSET))

        def _parse_status(data: object) -> None | Unset | UsageSnapshotStatusEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = UsageSnapshotStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageSnapshotStatusEnum, data)

        status = _parse_status(d.pop("Status", UNSET))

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

        usage_query_input = cls(
            window=window,
            model=model,
            metric=metric,
            group_by=group_by,
            bucket_minutes=bucket_minutes,
            sort_by=sort_by,
            sort_direction=sort_direction,
            tenant_id=tenant_id,
            captain_id=captain_id,
            captain_ids=captain_ids,
            host_id=host_id,
            harbor_id=harbor_id,
            runtime=runtime,
            provider=provider,
            account_key=account_key,
            from_utc=from_utc,
            to_utc=to_utc,
            status=status,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        usage_query_input.additional_properties = d
        return usage_query_input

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
