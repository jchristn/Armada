from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.battery_run_status_enum import BatteryRunStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BatteryRun")

_WIRE_NAMES = camel_names(
    "Id",
    "Packs",
    "BatteryVersion",
    "RunCount",
    "Status",
    "IsEvaluation",
    "Pipeline",
    "TotalTasks",
    "PassedCount",
    "FailedCount",
    "CouldNotRunCount",
    "PendingEvaluationCount",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "CaptainId",
    "CaptainName",
    "Seed",
    "SamplingJson",
    "ConfigurationRevision",
    "ConfigurationJson",
    "Runtime",
    "Model",
    "ModelEndpointId",
    "InferenceHost",
    "FailureReason",
    "StartedUtc",
    "CompletedUtc",
)


@_attrs_define
class BatteryRun:
    """
    Attributes:
        id (str):
        packs (list[str]):
        battery_version (str):
        run_count (int):
        status (BatteryRunStatusEnum):
        is_evaluation (bool):
        pipeline (str):
        total_tasks (int):
        passed_count (int):
        failed_count (int):
        could_not_run_count (int):
        pending_evaluation_count (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        seed (int | None | Unset):
        sampling_json (None | str | Unset):
        configuration_revision (None | str | Unset):
        configuration_json (None | str | Unset):
        runtime (None | str | Unset):
        model (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        inference_host (None | str | Unset):
        failure_reason (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    packs: list[str]
    battery_version: str
    run_count: int
    status: BatteryRunStatusEnum
    is_evaluation: bool
    pipeline: str
    total_tasks: int
    passed_count: int
    failed_count: int
    could_not_run_count: int
    pending_evaluation_count: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    seed: int | None | Unset = UNSET
    sampling_json: None | str | Unset = UNSET
    configuration_revision: None | str | Unset = UNSET
    configuration_json: None | str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    inference_host: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        packs = self.packs

        battery_version = self.battery_version

        run_count = self.run_count

        status = self.status.value

        is_evaluation = self.is_evaluation

        pipeline = self.pipeline

        total_tasks = self.total_tasks

        passed_count = self.passed_count

        failed_count = self.failed_count

        could_not_run_count = self.could_not_run_count

        pending_evaluation_count = self.pending_evaluation_count

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        seed: int | None | Unset
        if isinstance(self.seed, Unset):
            seed = UNSET
        else:
            seed = self.seed

        sampling_json: None | str | Unset
        if isinstance(self.sampling_json, Unset):
            sampling_json = UNSET
        else:
            sampling_json = self.sampling_json

        configuration_revision: None | str | Unset
        if isinstance(self.configuration_revision, Unset):
            configuration_revision = UNSET
        else:
            configuration_revision = self.configuration_revision

        configuration_json: None | str | Unset
        if isinstance(self.configuration_json, Unset):
            configuration_json = UNSET
        else:
            configuration_json = self.configuration_json

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        inference_host: None | str | Unset
        if isinstance(self.inference_host, Unset):
            inference_host = UNSET
        else:
            inference_host = self.inference_host

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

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
                "Packs": packs,
                "BatteryVersion": battery_version,
                "RunCount": run_count,
                "Status": status,
                "IsEvaluation": is_evaluation,
                "Pipeline": pipeline,
                "TotalTasks": total_tasks,
                "PassedCount": passed_count,
                "FailedCount": failed_count,
                "CouldNotRunCount": could_not_run_count,
                "PendingEvaluationCount": pending_evaluation_count,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if seed is not UNSET:
            field_dict["Seed"] = seed
        if sampling_json is not UNSET:
            field_dict["SamplingJson"] = sampling_json
        if configuration_revision is not UNSET:
            field_dict["ConfigurationRevision"] = configuration_revision
        if configuration_json is not UNSET:
            field_dict["ConfigurationJson"] = configuration_json
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if inference_host is not UNSET:
            field_dict["InferenceHost"] = inference_host
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        packs = cast(list[str], d.pop("Packs"))

        battery_version = d.pop("BatteryVersion")

        run_count = d.pop("RunCount")

        status = BatteryRunStatusEnum(d.pop("Status"))

        is_evaluation = d.pop("IsEvaluation")

        pipeline = d.pop("Pipeline")

        total_tasks = d.pop("TotalTasks")

        passed_count = d.pop("PassedCount")

        failed_count = d.pop("FailedCount")

        could_not_run_count = d.pop("CouldNotRunCount")

        pending_evaluation_count = d.pop("PendingEvaluationCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_seed(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        seed = _parse_seed(d.pop("Seed", UNSET))

        def _parse_sampling_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sampling_json = _parse_sampling_json(d.pop("SamplingJson", UNSET))

        def _parse_configuration_revision(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        configuration_revision = _parse_configuration_revision(d.pop("ConfigurationRevision", UNSET))

        def _parse_configuration_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        configuration_json = _parse_configuration_json(d.pop("ConfigurationJson", UNSET))

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_inference_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inference_host = _parse_inference_host(d.pop("InferenceHost", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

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

        battery_run = cls(
            id=id,
            packs=packs,
            battery_version=battery_version,
            run_count=run_count,
            status=status,
            is_evaluation=is_evaluation,
            pipeline=pipeline,
            total_tasks=total_tasks,
            passed_count=passed_count,
            failed_count=failed_count,
            could_not_run_count=could_not_run_count,
            pending_evaluation_count=pending_evaluation_count,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            captain_id=captain_id,
            captain_name=captain_name,
            seed=seed,
            sampling_json=sampling_json,
            configuration_revision=configuration_revision,
            configuration_json=configuration_json,
            runtime=runtime,
            model=model,
            model_endpoint_id=model_endpoint_id,
            inference_host=inference_host,
            failure_reason=failure_reason,
            started_utc=started_utc,
            completed_utc=completed_utc,
        )

        battery_run.additional_properties = d
        return battery_run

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
