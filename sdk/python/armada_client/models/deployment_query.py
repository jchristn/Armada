from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.deployment_status_enum import DeploymentStatusEnum
from ..models.deployment_verification_status_enum import DeploymentVerificationStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="DeploymentQuery")

_WIRE_NAMES = camel_names(
    "TenantId",
    "UserId",
    "VesselId",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "ReleaseId",
    "MissionId",
    "VoyageId",
    "CheckRunId",
    "Status",
    "VerificationStatus",
    "Search",
    "FromUtc",
    "ToUtc",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class DeploymentQuery:
    """
    Attributes:
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        vessel_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        release_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        check_run_id (None | str | Unset):
        status (DeploymentStatusEnum | None | Unset):
        verification_status (DeploymentVerificationStatusEnum | None | Unset):
        search (None | str | Unset):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    check_run_id: None | str | Unset = UNSET
    status: DeploymentStatusEnum | None | Unset = UNSET
    verification_status: DeploymentVerificationStatusEnum | None | Unset = UNSET
    search: None | str | Unset = UNSET
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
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

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        check_run_id: None | str | Unset
        if isinstance(self.check_run_id, Unset):
            check_run_id = UNSET
        else:
            check_run_id = self.check_run_id

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, DeploymentStatusEnum):
            status = self.status.value
        else:
            status = self.status

        verification_status: None | str | Unset
        if isinstance(self.verification_status, Unset):
            verification_status = UNSET
        elif isinstance(self.verification_status, DeploymentVerificationStatusEnum):
            verification_status = self.verification_status.value
        else:
            verification_status = self.verification_status

        search: None | str | Unset
        if isinstance(self.search, Unset):
            search = UNSET
        else:
            search = self.search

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
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if check_run_id is not UNSET:
            field_dict["CheckRunId"] = check_run_id
        if status is not UNSET:
            field_dict["Status"] = status
        if verification_status is not UNSET:
            field_dict["VerificationStatus"] = verification_status
        if search is not UNSET:
            field_dict["Search"] = search
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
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

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        check_run_id = _parse_check_run_id(d.pop("CheckRunId", UNSET))

        def _parse_status(data: object) -> DeploymentStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = DeploymentStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DeploymentStatusEnum | None | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_verification_status(data: object) -> DeploymentVerificationStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                verification_status_type_0 = DeploymentVerificationStatusEnum(data)

                return verification_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DeploymentVerificationStatusEnum | None | Unset, data)

        verification_status = _parse_verification_status(d.pop("VerificationStatus", UNSET))

        def _parse_search(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        search = _parse_search(d.pop("Search", UNSET))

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

        deployment_query = cls(
            tenant_id=tenant_id,
            user_id=user_id,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            check_run_id=check_run_id,
            status=status,
            verification_status=verification_status,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        deployment_query.additional_properties = d
        return deployment_query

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
